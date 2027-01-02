using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The ways a test gets a stored library: through the library port of its host, as the product stores one, so each
/// change has its record. The people and the texts are invented.
/// </summary>
internal static class LibraryFiller
{
    /// <summary>
    /// Fills the empty library of an account with every kind of item, by one change: a profile, two contacts, two
    /// jobs, two roles under the first job and one under the second, and two bullets under the first role.
    /// </summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="accountId">The id of a stored account.</param>
    /// <returns>A task whose result is the ids of the items, each list in its order.</returns>
    internal static async Task<Filled> FillAsync(WebApplicationFactory<Program> factory, Guid accountId)
    {
        ItemSeed[] seeds = NewSeeds(count: ItemsOfAFullLibrary);
        LibraryChangeResult result = await ChangeAsync(
                factory: factory,
                accountId: accountId,
                action: ChangeAction.BulletAdded,
                change: library => Fill(library: library, seeds: seeds));
        result.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        return new Filled(libraryId: accountId, ids: [.. seeds.Select(selector: seed => seed.Id)]);
    }

    /// <summary>Makes an account with a full library and signs the client in to it.</summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="client">A client of the same host, which keeps cookies.</param>
    /// <param name="email">The e-mail address of the new account.</param>
    /// <returns>A task whose result is the ids of the library and its items.</returns>
    internal static async Task<Filled> SignInWithALibraryAsync(
            WebApplicationFactory<Program> factory,
            HttpClient client,
            string email)
    {
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: email);
        return await FillAsync(factory: factory, accountId: accountId);
    }

    /// <summary>Adds a job with its first role at the end of the library of an account.</summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="accountId">The id of a stored account.</param>
    /// <param name="company">The name of the company.</param>
    /// <returns>A task whose result is the id of the job.</returns>
    internal static async Task<Guid> AddJobAsync(
            WebApplicationFactory<Program> factory,
            Guid accountId,
            string company)
    {
        ItemSeed[] seeds = NewSeeds(count: 2);
        LibraryChangeResult result = await ChangeAsync(
                factory: factory,
                accountId: accountId,
                action: ChangeAction.JobAdded,
                change: library => AddJob(library: library, job: seeds[0], role: seeds[1], company: company));
        result.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        return seeds[0].Id;
    }

    /// <summary>Changes the library of a stored account through the port of the host.</summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="accountId">The id of a stored account.</param>
    /// <param name="action">What the user does.</param>
    /// <param name="change">The change. It makes no id of its own, because it can run several times.</param>
    /// <returns>A task whose result is the one of the change.</returns>
    internal static async Task<LibraryChangeResult> ChangeAsync(
            WebApplicationFactory<Program> factory,
            Guid accountId,
            ChangeAction action,
            Func<UserLibrary, LibraryChangeResult> change)
    {
        LibraryChangeResult? result = await factory.Services.GetRequiredService<ILibraryStore>().ChangeAsync(
                accountId: accountId,
                action: action,
                change: (library, _) => change(library),
                cancellationToken: TestContext.Current.CancellationToken);
        return result.ShouldNotBeNull();
    }

    /// <summary>Makes the ids of new items with one moment of creation.</summary>
    /// <param name="count">How many items there will be.</param>
    /// <returns>The seeds, each with an id of its own.</returns>
    internal static ItemSeed[] NewSeeds(int count)
    {
        return
        [
            .. Enumerable.Range(start: 0, count: count).Select(selector: _ => new ItemSeed(
                    id: Guid.CreateVersion7(timestamp: _createdAt),
                    createdAt: _createdAt)),
        ];
    }

    /// <summary>Adds a job with its first role to a loaded library.</summary>
    /// <param name="library">The library.</param>
    /// <param name="job">The id of the job.</param>
    /// <param name="role">The id of the role.</param>
    /// <param name="company">The name of the company.</param>
    /// <returns>The result of the change.</returns>
    internal static LibraryChangeResult AddJob(UserLibrary library, ItemSeed job, ItemSeed role, string company)
    {
        return library.AddJob(
                jobSeed: job,
                jobValues: JobOf(company: company),
                roleSeed: role,
                roleValues: RoleOf(title: "Engineer"));
    }

    /// <summary>Makes the values of a job.</summary>
    /// <param name="company">The name of the company.</param>
    /// <returns>The values.</returns>
    internal static JobValues JobOf(string company)
    {
        return JobValues.Check(company: company, description: "Makes examples").Values.ShouldNotBeNull();
    }

    private const int ItemsOfAFullLibrary = 9;

    private static readonly DateTimeOffset _createdAt = new(
            year: 2027,
            month: 1,
            day: 2,
            hour: 3,
            minute: 4,
            second: 5,
            offset: TimeSpan.Zero);

    private static LibraryChangeResult Fill(UserLibrary library, ItemSeed[] seeds)
    {
        library.SaveProfile(
                version: null,
                values: ProfileValues.Check(fullName: "Ada Example", location: "Madrid").Values.ShouldNotBeNull());
        library.AddContact(
                seed: seeds[0],
                values: ContactOf(type: ContactType.Email, value: "ada@example.test", label: null));
        library.AddContact(
                seed: seeds[1],
                values: ContactOf(type: ContactType.Other, value: "https://blog.example.test", label: "Blog"));
        AddJob(library: library, job: seeds[2], role: seeds[4], company: "First Ltd");
        AddJob(library: library, job: seeds[3], role: seeds[6], company: "Second Ltd");
        library.AddRole(jobId: seeds[2].Id, seed: seeds[5], values: RoleOf(title: "Lead"));
        library.AddBullet(
                roleId: seeds[4].Id,
                seed: seeds[7],
                text: TextOf(
                        new TextRun(text: "Built \"it\" with ", isBold: false, link: null),
                        new TextRun(text: "José", isBold: true, link: "https://example.test/it")));
        return library.AddBullet(
                roleId: seeds[4].Id,
                seed: seeds[8],
                text: TextOf(new TextRun(text: "Kept it", isBold: false, link: null)));
    }

    private static ContactValues ContactOf(ContactType type, string value, string? label)
    {
        return ContactValues.Check(type: type, value: value, label: label).Values.ShouldNotBeNull();
    }

    private static RoleValues RoleOf(string title)
    {
        return RoleValues.Check(title: title, start: "2020", end: "2021-03", location: "Example City")
                .Values.ShouldNotBeNull();
    }

    private static FormattedText TextOf(params TextRun[] runs)
    {
        return BulletRules.Check(runs: runs).Values.ShouldNotBeNull();
    }

    /// <summary>The ids of a full library and its items.</summary>
    internal sealed class Filled
    {
        /// <summary>Initializes a new instance of the <see cref="Filled"/> class.</summary>
        /// <param name="libraryId">The id of the library, which is the id of its account.</param>
        /// <param name="ids">The ids of the items in the order of the properties.</param>
        internal Filled(Guid libraryId, Guid[] ids)
        {
            LibraryId = libraryId;
            ContactIds = ids[..2];
            JobIds = ids[2..4];
            RoleIds = ids[4..7];
            BulletIds = ids[7..];
        }

        /// <summary>Gets the id of the library, which is the id of its account.</summary>
        internal Guid LibraryId { get; }

        /// <summary>Gets the ids of the two contacts.</summary>
        internal IReadOnlyList<Guid> ContactIds { get; }

        /// <summary>Gets the ids of the two jobs.</summary>
        internal IReadOnlyList<Guid> JobIds { get; }

        /// <summary>Gets the ids of the roles: two under the first job, then the only one of the second.</summary>
        internal IReadOnlyList<Guid> RoleIds { get; }

        /// <summary>Gets the ids of the two bullets, both under the first role.</summary>
        internal IReadOnlyList<Guid> BulletIds { get; }
    }
}
