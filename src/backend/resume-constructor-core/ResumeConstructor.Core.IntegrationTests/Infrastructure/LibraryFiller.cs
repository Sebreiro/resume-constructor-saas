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
    /// <summary>The number of items of a full library, without its profile.</summary>
    internal const int ItemsOfAFullLibrary = ItemsOfTheFirstKinds + ItemsOfTheSections;

    /// <summary>The number of items that <see cref="AddSections"/> adds.</summary>
    internal const int ItemsOfTheSections = 18;

    /// <summary>
    /// Fills the empty library of an account with every kind of item, by one change: a profile, two contacts, two
    /// jobs, two roles under the first job and one under the second, two bullets under the first role, and what
    /// <see cref="AddSections"/> adds.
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
        result.Library.AddedItems.Count.ShouldBe(expected: ItemsOfAFullLibrary);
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

    /// <summary>
    /// Adds the sections beside the contacts and the jobs to a loaded library: two summaries, two skill groups with two
    /// skills in the first one, two education entries, two spoken languages, two projects, two certifications, and two
    /// custom sections with two items in the first one. The first item of each list has a value in every field, and the
    /// second one has as few as its kind allows. No two texts are the same, so each can be looked for.
    /// </summary>
    /// <param name="library">The library.</param>
    /// <param name="seeds">The ids of the items in this order, <see cref="ItemsOfTheSections"/> of them.</param>
    /// <returns>The result of the last add.</returns>
    internal static LibraryChangeResult AddSections(UserLibrary library, ItemSeed[] seeds)
    {
        LibraryChangeResult[] added =
        [
            .. AddSummaries(library: library, seeds: seeds[..2]),
            .. AddSkills(library: library, groups: seeds[2..4], skills: seeds[4..6]),
            .. AddEducation(library: library, seeds: seeds[6..8]),
            .. AddSpokenLanguages(library: library, seeds: seeds[8..10]),
            .. AddProjects(library: library, seeds: seeds[10..12]),
            .. AddCertifications(library: library, seeds: seeds[12..14]),
            .. AddCustomSections(library: library, sections: seeds[14..16], items: seeds[16..18]),
        ];
        added.ShouldAllBe(elementPredicate: result => result.Outcome == LibraryChangeOutcome.Done);
        return added[^1];
    }

    /// <summary>Makes the values of a job.</summary>
    /// <param name="company">The name of the company.</param>
    /// <returns>The values.</returns>
    internal static JobValues JobOf(string company)
    {
        return JobValues.Check(company: company, description: "Makes examples").Values.ShouldNotBeNull();
    }

    private const int ItemsOfTheFirstKinds = 9;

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
        library.Add(
                seed: seeds[0],
                values: ContactOf(type: ContactType.Email, value: "ada@example.test", label: null));
        library.Add(
                seed: seeds[1],
                values: ContactOf(type: ContactType.Other, value: "https://blog.example.test", label: "Blog"));
        AddJob(library: library, job: seeds[2], role: seeds[4], company: "First Ltd");
        AddJob(library: library, job: seeds[3], role: seeds[6], company: "Second Ltd");
        library.Add(parentId: seeds[2].Id, seed: seeds[5], values: RoleOf(title: "Lead"));
        AddSections(library: library, seeds: seeds[ItemsOfTheFirstKinds..]);
        library.Add(
                parentId: seeds[4].Id,
                seed: seeds[7],
                values: BulletOf(
                        new TextRun(text: "Built \"it\" with ", isBold: false, link: null),
                        new TextRun(text: "José", isBold: true, link: "https://example.test/it")));
        return library.Add(
                parentId: seeds[4].Id,
                seed: seeds[8],
                values: BulletOf(new TextRun(text: "Kept it", isBold: false, link: null)));
    }

    private static LibraryChangeResult[] AddSummaries(UserLibrary library, ItemSeed[] seeds)
    {
        return
        [
            library.Add(
                    seed: seeds[0],
                    values: SummaryValues.Check(
                            runs:
                            [
                                new TextRun(text: "Steady workshop builder, ", isBold: false, link: null),
                                new TextRun(text: "tidy by habit", isBold: true, link: null),
                            ],
                            label: "For a workshop").Values.ShouldNotBeNull()),
            library.Add(
                    seed: seeds[1],
                    values: SummaryValues.Check(
                            runs: [new TextRun(text: "Calm teacher of crafts", isBold: false, link: null)],
                            label: null).Values.ShouldNotBeNull()),
        ];
    }

    private static LibraryChangeResult[] AddSkills(UserLibrary library, ItemSeed[] groups, ItemSeed[] skills)
    {
        return
        [
            library.Add(
                    seed: groups[0],
                    values: SkillGroupValues.Check(name: "Hand tools").Values.ShouldNotBeNull()),
            library.Add(
                    seed: groups[1],
                    values: SkillGroupValues.Check(name: "Measuring").Values.ShouldNotBeNull()),
            library.Add(
                    parentId: groups[0].Id,
                    seed: skills[0],
                    values: SkillValues.Check(name: "Japanese saw").Values.ShouldNotBeNull()),
            library.Add(
                    parentId: groups[0].Id,
                    seed: skills[1],
                    values: SkillValues.Check(name: "Block plane").Values.ShouldNotBeNull()),
        ];
    }

    private static LibraryChangeResult[] AddEducation(UserLibrary library, ItemSeed[] seeds)
    {
        return
        [
            library.Add(
                    seed: seeds[0],
                    values: EducationValues.Check(
                            qualification: "Diploma in Joinery",
                            institution: "Example Polytechnic",
                            location: "Toledo",
                            start: "2011-09",
                            end: "2014",
                            runs:
                            [
                                new TextRun(text: "Wrote about ", isBold: false, link: null),
                                new TextRun(text: "dovetails", isBold: false, link: "https://example.test/thesis"),
                            ]).Values.ShouldNotBeNull()),
            library.Add(
                    seed: seeds[1],
                    values: EducationValues.Check(
                            qualification: "Course in glazing",
                            institution: "Example Evening School",
                            location: null,
                            start: null,
                            end: null,
                            runs: null).Values.ShouldNotBeNull()),
        ];
    }

    private static LibraryChangeResult[] AddSpokenLanguages(UserLibrary library, ItemSeed[] seeds)
    {
        return
        [
            library.Add(
                    seed: seeds[0],
                    values: SpokenLanguageValues.Check(name: "Castilian", level: LanguageLevel.Native)
                            .Values.ShouldNotBeNull()),
            library.Add(
                    seed: seeds[1],
                    values: SpokenLanguageValues.Check(name: "Esperanto", level: LanguageLevel.A2)
                            .Values.ShouldNotBeNull()),
        ];
    }

    private static LibraryChangeResult[] AddProjects(UserLibrary library, ItemSeed[] seeds)
    {
        return
        [
            library.Add(
                    seed: seeds[0],
                    values: ProjectValues.Check(
                            name: "Garden shed",
                            link: "https://example.test/shed",
                            start: "2022-04",
                            end: "2022-10",
                            runs: [new TextRun(text: "Raised the roof alone", isBold: true, link: null)])
                            .Values.ShouldNotBeNull()),
            library.Add(
                    seed: seeds[1],
                    values: ProjectValues.Check(name: "Reading lamp", link: null, start: null, end: null, runs: null)
                            .Values.ShouldNotBeNull()),
        ];
    }

    private static LibraryChangeResult[] AddCertifications(UserLibrary library, ItemSeed[] seeds)
    {
        return
        [
            library.Add(
                    seed: seeds[0],
                    values: CertificationValues.Check(
                            name: "Safe lifting",
                            issuer: "Example Guild",
                            issued: "2020-05",
                            expires: "2025",
                            link: "https://example.test/lifting").Values.ShouldNotBeNull()),
            library.Add(
                    seed: seeds[1],
                    values: CertificationValues.Check(
                            name: "Basic first aid",
                            issuer: null,
                            issued: null,
                            expires: null,
                            link: null).Values.ShouldNotBeNull()),
        ];
    }

    private static LibraryChangeResult[] AddCustomSections(UserLibrary library, ItemSeed[] sections, ItemSeed[] items)
    {
        return
        [
            library.Add(
                    seed: sections[0],
                    values: CustomSectionValues.Check(title: "Volunteer work").Values.ShouldNotBeNull()),
            library.Add(
                    seed: sections[1],
                    values: CustomSectionValues.Check(title: "Exhibitions").Values.ShouldNotBeNull()),
            library.Add(
                    parentId: sections[0].Id,
                    seed: items[0],
                    values: CustomItemValues.Check(
                            title: "Repair evening host",
                            subtitle: "Example Neighbourhood",
                            start: "2018",
                            end: "2019-11",
                            runs: [new TextRun(text: "Mended forty radios", isBold: false, link: null)])
                            .Values.ShouldNotBeNull()),
            library.Add(
                    parentId: sections[0].Id,
                    seed: items[1],
                    values: CustomItemValues.Check(
                            title: "Toy collection",
                            subtitle: null,
                            start: null,
                            end: null,
                            runs: null).Values.ShouldNotBeNull()),
        ];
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

    private static BulletValues BulletOf(params TextRun[] runs)
    {
        return BulletValues.Check(runs: runs).Values.ShouldNotBeNull();
    }

    /// <summary>The ids of a full library and its items.</summary>
    internal sealed class Filled
    {
        /// <summary>Initializes a new instance of the <see cref="Filled"/> class.</summary>
        /// <param name="libraryId">The id of the library, which is the id of its account.</param>
        /// <param name="ids">
        /// The ids of the items in the order of the properties, <see cref="ItemsOfAFullLibrary"/> of them.
        /// </param>
        internal Filled(Guid libraryId, Guid[] ids)
        {
            LibraryId = libraryId;
            ContactIds = ids[..2];
            JobIds = ids[2..4];
            RoleIds = ids[4..7];
            BulletIds = ids[7..9];
            SummaryIds = ids[9..11];
            SkillGroupIds = ids[11..13];
            SkillIds = ids[13..15];
            EducationIds = ids[15..17];
            SpokenLanguageIds = ids[17..19];
            ProjectIds = ids[19..21];
            CertificationIds = ids[21..23];
            CustomSectionIds = ids[23..25];
            CustomItemIds = ids[25..27];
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

        /// <summary>Gets the ids of the two summaries.</summary>
        internal IReadOnlyList<Guid> SummaryIds { get; }

        /// <summary>Gets the ids of the two skill groups.</summary>
        internal IReadOnlyList<Guid> SkillGroupIds { get; }

        /// <summary>Gets the ids of the two skills, both in the first group.</summary>
        internal IReadOnlyList<Guid> SkillIds { get; }

        /// <summary>Gets the ids of the two education entries.</summary>
        internal IReadOnlyList<Guid> EducationIds { get; }

        /// <summary>Gets the ids of the two spoken languages.</summary>
        internal IReadOnlyList<Guid> SpokenLanguageIds { get; }

        /// <summary>Gets the ids of the two projects.</summary>
        internal IReadOnlyList<Guid> ProjectIds { get; }

        /// <summary>Gets the ids of the two certifications.</summary>
        internal IReadOnlyList<Guid> CertificationIds { get; }

        /// <summary>Gets the ids of the two custom sections.</summary>
        internal IReadOnlyList<Guid> CustomSectionIds { get; }

        /// <summary>Gets the ids of the two custom items, both in the first section.</summary>
        internal IReadOnlyList<Guid> CustomItemIds { get; }
    }
}
