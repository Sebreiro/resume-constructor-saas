using System;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.DAL.Resumes;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Resumes;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The ways a test gets a stored resume. They write through a context of the host with the counter of the resume and an
/// action, so each change has its record. The names are invented.
/// </summary>
internal static class ResumeFiller
{
    /// <summary>The name of a resume for which the test names none.</summary>
    internal const string Name = "Workshop lead";

    /// <summary>The number of rows about items in a filled resume.</summary>
    internal const int ItemRows = 4;

    /// <summary>The number of rows about fixed sections in a filled resume.</summary>
    internal const int SectionRows = 2;

    /// <summary>
    /// Stores one resume with every form of a row, by one change: an item that is in, one that is left out, one that
    /// has only a place, an own section with a place, and two fixed sections with the places around it.
    /// </summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="library">The full library of the account, which <see cref="LibraryFiller"/> made.</param>
    /// <param name="name">The name of the resume.</param>
    /// <returns>A task whose result is the ids of the resume and of what it names.</returns>
    internal static async Task<Filled> FillAsync(
            WebApplicationFactory<Program> factory,
            LibraryFiller.Filled library,
            string name = Name)
    {
        Resume resume = NewResume(accountId: library.LibraryId, name: name);
        var filled = new Filled(resumeId: resume.Id, library: library);
        ResumeItem shown = NewItem(resume: resume, itemId: filled.ShownItemId);
        shown.Show(isShown: true);
        ResumeItem leftOut = NewItem(resume: resume, itemId: filled.LeftOutItemId);
        leftOut.Show(isShown: false);
        ResumeItem placed = NewItem(resume: resume, itemId: filled.PlacedItemId);
        placed.MoveTo(position: 1);
        ResumeItem ownSection = NewItem(resume: resume, itemId: filled.OwnSectionId);
        ownSection.MoveTo(position: 2);
        await AddAsync(
                factory: factory,
                resume: resume,
                shown,
                leftOut,
                placed,
                ownSection,
                NewSection(resume: resume, section: FixedSection.Skills, position: 1),
                NewSection(resume: resume, section: FixedSection.WorkExperience, position: 3));
        return filled;
    }

    /// <summary>Makes an account with a full library and a filled resume, and signs the client in to it.</summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="client">A client of the same host, which keeps cookies.</param>
    /// <param name="email">The e-mail address of the new account.</param>
    /// <returns>A task whose result is the ids of the resume, of what it names and of the library.</returns>
    internal static async Task<Filled> SignInWithAResumeAsync(
            WebApplicationFactory<Program> factory,
            HttpClient client,
            string email)
    {
        return await FillAsync(
                factory: factory,
                library: await LibraryFiller.SignInWithALibraryAsync(factory: factory, client: client, email: email));
    }

    /// <summary>Stores a new resume with its counter and its rows, as the creation of a resume.</summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="resume">The resume, which also gives the owner.</param>
    /// <param name="rows">Its rows about items and sections.</param>
    /// <returns>A task that completes when the resume is stored.</returns>
    internal static async Task AddAsync(
            WebApplicationFactory<Program> factory,
            Resume resume,
            params object[] rows)
    {
        await using ResumeDbContext context = await factory.Services.GetRequiredService<OwnedContexts>().OpenAsync(
                accountId: resume.AccountId,
                cancellationToken: TestContext.Current.CancellationToken);
        context.Add(entity: resume);
        context.Add(entity: new ResumeRevision(accountId: resume.AccountId, resumeId: resume.Id));
        context.AddRange(entities: rows);
        await SaveAsync(context: context, resumeId: resume.Id, action: ChangeAction.ResumeCreated);
    }

    /// <summary>Saves a context as one change of a resume, whose counter the context holds.</summary>
    /// <param name="context">The context with the changed rows.</param>
    /// <param name="resumeId">The id of the resume.</param>
    /// <param name="action">What the user does.</param>
    /// <returns>A task that completes when the change is stored.</returns>
    internal static async Task SaveAsync(ResumeDbContext context, Guid resumeId, ChangeAction action)
    {
        context.BeginChange(stamp: new ChangeStamp(
                scope: ChangeScope.Resume,
                scopeId: resumeId,
                action: action,
                changedAt: LibraryFiller.NewSeeds(count: 1)[0].CreatedAt));
        await context.SaveChangesAsync(cancellationToken: TestContext.Current.CancellationToken);
    }

    /// <summary>Makes a resume that is not stored yet.</summary>
    /// <param name="accountId">The id of the account that owns it.</param>
    /// <param name="name">Its name.</param>
    /// <returns>The resume.</returns>
    internal static Resume NewResume(Guid accountId, string name = Name)
    {
        return new Resume(
                seed: LibraryFiller.NewSeeds(count: 1)[0],
                accountId: accountId,
                values: ResumeNameValues.Check(name: name).Values.ShouldNotBeNull());
    }

    /// <summary>Makes a row about an item, without a word on the tick and without a place.</summary>
    /// <param name="resume">The resume that says it.</param>
    /// <param name="itemId">The id of the library item.</param>
    /// <returns>The row, which is not stored yet.</returns>
    internal static ResumeItem NewItem(Resume resume, Guid itemId)
    {
        return new ResumeItem(id: LibraryFiller.NewSeeds(count: 1)[0].Id, resume: resume, itemId: itemId);
    }

    /// <summary>Makes a row with the place of a fixed section.</summary>
    /// <param name="resume">The resume the place belongs to.</param>
    /// <param name="section">The section.</param>
    /// <param name="position">Its place.</param>
    /// <returns>The row, which is not stored yet.</returns>
    internal static ResumeSection NewSection(Resume resume, FixedSection section, int position)
    {
        var row = new ResumeSection(id: LibraryFiller.NewSeeds(count: 1)[0].Id, resume: resume, section: section);
        row.MoveTo(position: position);
        return row;
    }

    /// <summary>The ids of a filled resume and of the library items it names.</summary>
    internal sealed class Filled
    {
        /// <summary>Initializes a new instance of the <see cref="Filled"/> class.</summary>
        /// <param name="resumeId">The id of the resume.</param>
        /// <param name="library">The library the resume selects from.</param>
        internal Filled(Guid resumeId, LibraryFiller.Filled library)
        {
            ResumeId = resumeId;
            Library = library;
            ShownItemId = library.JobIds[0];
            LeftOutItemId = library.ContactIds[1];
            PlacedItemId = library.RoleIds[2];
            OwnSectionId = library.CustomSectionIds[0];
        }

        /// <summary>Gets the id of the resume.</summary>
        internal Guid ResumeId { get; }

        /// <summary>Gets the ids of the library the resume selects from, which has the id of its account.</summary>
        internal LibraryFiller.Filled Library { get; }

        /// <summary>Gets the id of the item that is in: the first job.</summary>
        internal Guid ShownItemId { get; }

        /// <summary>Gets the id of the item that is left out: the second contact.</summary>
        internal Guid LeftOutItemId { get; }

        /// <summary>Gets the id of the item that has only a place: the only role of the second job.</summary>
        internal Guid PlacedItemId { get; }

        /// <summary>Gets the id of the own section with the second place: the first custom section.</summary>
        internal Guid OwnSectionId { get; }
    }
}
