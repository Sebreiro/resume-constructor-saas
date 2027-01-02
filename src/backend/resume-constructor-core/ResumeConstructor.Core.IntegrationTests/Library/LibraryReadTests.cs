using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the route that answers the whole library of the signed-in account: what it answers for an empty and for
/// a full library, that no cache keeps an answer, and that a caller without an account gets 401.
/// </summary>
public sealed class LibraryReadTests
{
    /// <summary>
    /// A user who saved nothing gets 200 with the id of the library and an empty list of every kind that stands in it.
    /// The profile is left out.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetLibrary_NewUser_AnswersEmptyListsAndNoProfile()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        LibraryAnswer answer = await LibraryCalls.GetLibraryAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        answer.Text.ShouldBe(
                expected: $$"""{"libraryId":"{{accountId}}","contacts":[],"jobs":[],"summaries":[],"education":[]"""
                        + ""","skillGroups":[],"spokenLanguages":[],"projects":[],"certifications":[]"""
                        + ""","customSections":[]}""");
    }

    /// <summary>
    /// A full library is answered whole, with every kind in the order its user gave it and not in the order in which
    /// the items were made, and a second read gives the same answer. Each item has its id, its version and the moment
    /// it was made, and a value that is not there is left out. A group without skills and a section without items have
    /// an empty list.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetLibrary_FullLibrary_AnswersEveryKindInItsOrder()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        LibraryFiller.Filled ids = await LibraryFiller.FillAsync(factory: factory, accountId: accountId);
        LibraryChangeResult turned = await LibraryFiller.ChangeAsync(
                factory: factory,
                accountId: accountId,
                action: ChangeAction.BulletsReordered,
                change: library => TurnEveryList(library: library, ids: ids));

        LibraryAnswer answer = await LibraryCalls.GetLibraryAsync(client: client);
        LibraryAnswer again = await LibraryCalls.GetLibraryAsync(client: client);

        turned.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        answer.ShouldHoldJson(expected: TurnedLibrary(accountId: accountId, ids: ids));
        again.Text.ShouldBe(expected: answer.Text);
    }

    /// <summary>
    /// Each type of a contact that a library can hold is answered by its own name.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="value">A value of that type.</param>
    /// <param name="label">The label, which only the last type has.</param>
    /// <param name="expected">The name in the answer.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(ContactType.Email, "ada@example.test", null, "Email")]
    [InlineData(ContactType.Phone, "+00 1", null, "Phone")]
    [InlineData(ContactType.LinkedIn, "https://in.example.test", null, "LinkedIn")]
    [InlineData(ContactType.GitHub, "https://git.example.test", null, "GitHub")]
    [InlineData(ContactType.Website, "https://www.example.test", null, "Website")]
    [InlineData(ContactType.Other, "https://blog.example.test", "Blog", "Other")]
    public async Task GetLibrary_EachTypeOfContact_IsAnsweredByItsName(
            ContactType type,
            string value,
            string? label,
            string expected)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        ItemSeed seed = LibraryFiller.NewSeeds(count: 1)[0];
        ContactValues values = ContactValues.Check(type: type, value: value, label: label).Values.ShouldNotBeNull();
        await LibraryFiller.ChangeAsync(
                factory: factory,
                accountId: accountId,
                action: ChangeAction.ContactAdded,
                change: library => library.Add(seed: seed, values: values));

        LibraryAnswer answer = await LibraryCalls.GetLibraryAsync(client: client);

        answer.Body["contacts"].ShouldNotBeNull()[0].ShouldNotBeNull()["type"].ShouldNotBeNull().GetValue<string>()
                .ShouldBe(expected: expected);
    }

    /// <summary>
    /// Each level of a spoken language is answered by its own name, which is the step and never a word for it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetLibrary_EachLevelOfALanguage_IsAnsweredByItsName()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        foreach (LanguageLevel level in Enum.GetValues<LanguageLevel>())
        {
            await AddLanguageAsync(factory: factory, accountId: accountId, level: level);
        }

        LibraryAnswer answer = await LibraryCalls.GetLibraryAsync(client: client);

        answer.Body["spokenLanguages"].ShouldNotBeNull().AsArray()
                .Select(selector: language => language?["level"]?.GetValue<string>())
                .ShouldBe(expected: ["A1", "A2", "B1", "B2", "C1", "C2", "Native"]);
    }

    /// <summary>
    /// A stored level that has no name stops the answer: the read fails, and no other level is shown in its place.
    /// </summary>
    /// <param name="level">The number of the level in the database.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public async Task GetLibrary_StoredLevelWithoutAName_StopsTheAnswer(int level)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        await AddLanguageAsync(factory: factory, accountId: accountId, level: LanguageLevel.A1);
        await StoreLevelAsync(factory: factory, accountId: accountId, level: (LanguageLevel)level);

        LibraryAnswer answer = await LibraryCalls.GetLibraryAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.InternalServerError, customMessage: answer.Text);
        answer.Body.ContainsKey(propertyName: "spokenLanguages").ShouldBeFalse();
    }

    /// <summary>
    /// No cache may keep an answer: not the one with an empty library, not the one with a full library and not the
    /// one that ends the session.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetLibrary_AnyAnswer_IsNotStored()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        LibraryAnswer empty = await LibraryCalls.GetLibraryAsync(client: client);
        await LibraryFiller.FillAsync(factory: factory, accountId: accountId);
        LibraryAnswer full = await LibraryCalls.GetLibraryAsync(client: client);
        await LibraryCalls.RemoveAccountAsync(factory: factory, accountId: accountId);
        LibraryAnswer gone = await LibraryCalls.GetLibraryAsync(client: client);

        empty.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        empty.IsNoStore.ShouldBeTrue();
        full.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        full.IsNoStore.ShouldBeTrue();
        gone.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        gone.IsNoStore.ShouldBeTrue();
    }

    /// <summary>A call without a session gets 401 with the code <c>NotSignedIn</c> and sets no cookie.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetLibrary_WithoutASession_Answers401()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();

        LibraryAnswer answer = await LibraryCalls.GetLibraryAsync(client: client);

        answer.ShouldRefuse(statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
        answer.EndsTheSession.ShouldBeFalse();
    }

    /// <summary>
    /// A session whose account is gone gets 401 with the code <c>NotSignedIn</c>, not an empty library, and the answer
    /// deletes the cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetLibrary_AccountIsGone_Answers401AndEndsTheSession()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        await LibraryCalls.RemoveAccountAsync(factory: factory, accountId: accountId);

        LibraryAnswer answer = await LibraryCalls.GetLibraryAsync(client: client);

        answer.ShouldRefuse(statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
        answer.EndsTheSession.ShouldBeTrue();
    }

    /// <summary>
    /// A session that names no account gets 401 with the code <c>NotSignedIn</c>, and the answer deletes the cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetLibrary_SessionNamesNoAccount_Answers401AndEndsTheSession()
    {
        await using var factory = new ResumeApiFactory(testServices: SessionWithoutAccount.AddTo);
        using HttpClient client = factory.CreateClient();
        await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        LibraryAnswer answer = await LibraryCalls.GetLibraryAsync(client: client);

        answer.ShouldRefuse(statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
        answer.EndsTheSession.ShouldBeTrue();
    }

    private const string Email = "ada.lovelace@example.test";

    /// <summary>What an answer says of an item of the filler that nobody edited, as members of its JSON.</summary>
    private const string FirstVersion = $$"""
            "version": 1, "createdAt": "{{LibraryCalls.MomentOfTheFiller}}"
            """;

    private static async Task AddLanguageAsync(ResumeApiFactory factory, Guid accountId, LanguageLevel level)
    {
        ItemSeed seed = LibraryFiller.NewSeeds(count: 1)[0];
        SpokenLanguageValues values = SpokenLanguageValues.Check(name: $"Language {level}", level: level)
                .Values.ShouldNotBeNull();
        LibraryChangeResult added = await LibraryFiller.ChangeAsync(
                factory: factory,
                accountId: accountId,
                action: ChangeAction.SpokenLanguageAdded,
                change: library => library.Add(seed: seed, values: values));
        added.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
    }

    /// <summary>Writes a level past the rules, as no code of the product can.</summary>
    private static async Task StoreLevelAsync(ResumeApiFactory factory, Guid accountId, LanguageLevel level)
    {
        await using ResumeDbContext context = await factory.Services.GetRequiredService<OwnedContexts>().OpenAsync(
                accountId: accountId,
                cancellationToken: TestContext.Current.CancellationToken);
        int changed = await context.Set<SpokenLanguage>().ExecuteUpdateAsync(
                setPropertyCalls: setters => setters.SetProperty(
                        propertyExpression: language => language.Level,
                        valueExpression: level),
                cancellationToken: TestContext.Current.CancellationToken);
        changed.ShouldBe(expected: 1);
    }

    private static LibraryChangeResult TurnEveryList(UserLibrary library, LibraryFiller.Filled ids)
    {
        library.Order<Contact>(parentId: null, ids: [.. ids.ContactIds.Reverse()]);
        library.Order<Job>(parentId: null, ids: [.. ids.JobIds.Reverse()]);
        library.Order<Role>(parentId: ids.JobIds[0], ids: [ids.RoleIds[1], ids.RoleIds[0]]);
        library.Order<Bullet>(parentId: ids.RoleIds[0], ids: [.. ids.BulletIds.Reverse()]);
        library.Order<Summary>(parentId: null, ids: [.. ids.SummaryIds.Reverse()]);
        library.Order<Education>(parentId: null, ids: [.. ids.EducationIds.Reverse()]);
        library.Order<SkillGroup>(parentId: null, ids: [.. ids.SkillGroupIds.Reverse()]);
        library.Order<Skill>(parentId: ids.SkillGroupIds[0], ids: [.. ids.SkillIds.Reverse()]);
        library.Order<SpokenLanguage>(parentId: null, ids: [.. ids.SpokenLanguageIds.Reverse()]);
        library.Order<Project>(parentId: null, ids: [.. ids.ProjectIds.Reverse()]);
        library.Order<Certification>(parentId: null, ids: [.. ids.CertificationIds.Reverse()]);
        library.Order<CustomSection>(parentId: null, ids: [.. ids.CustomSectionIds.Reverse()]);
        return library.Order<CustomItem>(parentId: ids.CustomSectionIds[0], ids: [.. ids.CustomItemIds.Reverse()]);
    }

    /// <summary>Gives the library of the filler as JSON, with every list turned round.</summary>
    private static string TurnedLibrary(Guid accountId, LibraryFiller.Filled ids)
    {
        return $$"""
                {
                  "libraryId": "{{accountId}}",
                  "profile": {"version": 1, "fullName": "Ada Example", "location": "Madrid"},
                  "contacts": {{TurnedContacts(ids: ids)}},
                  "jobs": {{TurnedJobs(ids: ids)}},
                  "summaries": {{TurnedSummaries(ids: ids)}},
                  "education": {{TurnedEducation(ids: ids)}},
                  "skillGroups": {{TurnedSkillGroups(ids: ids)}},
                  "spokenLanguages": {{TurnedSpokenLanguages(ids: ids)}},
                  "projects": {{TurnedProjects(ids: ids)}},
                  "certifications": {{TurnedCertifications(ids: ids)}},
                  "customSections": {{TurnedCustomSections(ids: ids)}}
                }
                """;
    }

    private static string TurnedContacts(LibraryFiller.Filled ids)
    {
        return $$"""
                [
                  {
                    "id": "{{ids.ContactIds[1]}}", {{FirstVersion}},
                    "type": "Other", "value": "https://blog.example.test", "label": "Blog"
                  },
                  {"id": "{{ids.ContactIds[0]}}", {{FirstVersion}}, "type": "Email", "value": "ada@example.test"}
                ]
                """;
    }

    private static string TurnedJobs(LibraryFiller.Filled ids)
    {
        return $$"""
                [
                  {
                    "id": "{{ids.JobIds[1]}}", {{FirstVersion}},
                    "company": "Second Ltd", "description": "Makes examples",
                    "roles": [
                      {
                        "id": "{{ids.RoleIds[2]}}", {{FirstVersion}}, "title": "Engineer",
                        "start": "2020", "end": "2021-03", "location": "Example City", "bullets": []
                      }
                    ]
                  },
                  {
                    "id": "{{ids.JobIds[0]}}", {{FirstVersion}},
                    "company": "First Ltd", "description": "Makes examples",
                    "roles": [
                      {
                        "id": "{{ids.RoleIds[1]}}", {{FirstVersion}}, "title": "Lead",
                        "start": "2020", "end": "2021-03", "location": "Example City", "bullets": []
                      },
                      {
                        "id": "{{ids.RoleIds[0]}}", {{FirstVersion}}, "title": "Engineer",
                        "start": "2020", "end": "2021-03", "location": "Example City",
                        "bullets": {{TurnedBullets(ids: ids)}}
                      }
                    ]
                  }
                ]
                """;
    }

    private static string TurnedBullets(LibraryFiller.Filled ids)
    {
        return $$"""
                [
                  {
                    "id": "{{ids.BulletIds[1]}}", {{FirstVersion}},
                    "runs": [{"text": "Kept it", "bold": false}]
                  },
                  {
                    "id": "{{ids.BulletIds[0]}}", {{FirstVersion}},
                    "runs": [
                      {"text": "Built \"it\" with ", "bold": false},
                      {"text": "José", "bold": true, "link": "https://example.test/it"}
                    ]
                  }
                ]
                """;
    }

    private static string TurnedSummaries(LibraryFiller.Filled ids)
    {
        return $$"""
                [
                  {
                    "id": "{{ids.SummaryIds[1]}}", {{FirstVersion}},
                    "runs": [{"text": "Calm teacher of crafts", "bold": false}]
                  },
                  {
                    "id": "{{ids.SummaryIds[0]}}", {{FirstVersion}}, "label": "For a workshop",
                    "runs": [
                      {"text": "Steady workshop builder, ", "bold": false},
                      {"text": "tidy by habit", "bold": true}
                    ]
                  }
                ]
                """;
    }

    private static string TurnedEducation(LibraryFiller.Filled ids)
    {
        return $$"""
                [
                  {
                    "id": "{{ids.EducationIds[1]}}", {{FirstVersion}},
                    "qualification": "Course in glazing", "institution": "Example Evening School"
                  },
                  {
                    "id": "{{ids.EducationIds[0]}}", {{FirstVersion}},
                    "qualification": "Diploma in Joinery", "institution": "Example Polytechnic",
                    "location": "Toledo", "start": "2011-09", "end": "2014",
                    "runs": [
                      {"text": "Wrote about ", "bold": false},
                      {"text": "dovetails", "bold": false, "link": "https://example.test/thesis"}
                    ]
                  }
                ]
                """;
    }

    private static string TurnedSkillGroups(LibraryFiller.Filled ids)
    {
        return $$"""
                [
                  {"id": "{{ids.SkillGroupIds[1]}}", {{FirstVersion}}, "name": "Measuring", "skills": []},
                  {
                    "id": "{{ids.SkillGroupIds[0]}}", {{FirstVersion}}, "name": "Hand tools",
                    "skills": [
                      {"id": "{{ids.SkillIds[1]}}", {{FirstVersion}}, "name": "Block plane"},
                      {"id": "{{ids.SkillIds[0]}}", {{FirstVersion}}, "name": "Japanese saw"}
                    ]
                  }
                ]
                """;
    }

    private static string TurnedSpokenLanguages(LibraryFiller.Filled ids)
    {
        return $$"""
                [
                  {"id": "{{ids.SpokenLanguageIds[1]}}", {{FirstVersion}}, "name": "Esperanto", "level": "A2"},
                  {"id": "{{ids.SpokenLanguageIds[0]}}", {{FirstVersion}}, "name": "Castilian", "level": "Native"}
                ]
                """;
    }

    private static string TurnedProjects(LibraryFiller.Filled ids)
    {
        return $$"""
                [
                  {"id": "{{ids.ProjectIds[1]}}", {{FirstVersion}}, "name": "Reading lamp"},
                  {
                    "id": "{{ids.ProjectIds[0]}}", {{FirstVersion}},
                    "name": "Garden shed", "link": "https://example.test/shed",
                    "start": "2022-04", "end": "2022-10",
                    "runs": [{"text": "Raised the roof alone", "bold": true}]
                  }
                ]
                """;
    }

    private static string TurnedCertifications(LibraryFiller.Filled ids)
    {
        return $$"""
                [
                  {"id": "{{ids.CertificationIds[1]}}", {{FirstVersion}}, "name": "Basic first aid"},
                  {
                    "id": "{{ids.CertificationIds[0]}}", {{FirstVersion}},
                    "name": "Safe lifting", "issuer": "Example Guild",
                    "issued": "2020-05", "expires": "2025", "link": "https://example.test/lifting"
                  }
                ]
                """;
    }

    private static string TurnedCustomSections(LibraryFiller.Filled ids)
    {
        return $$"""
                [
                  {"id": "{{ids.CustomSectionIds[1]}}", {{FirstVersion}}, "title": "Exhibitions", "items": []},
                  {
                    "id": "{{ids.CustomSectionIds[0]}}", {{FirstVersion}}, "title": "Volunteer work",
                    "items": [
                      {"id": "{{ids.CustomItemIds[1]}}", {{FirstVersion}}, "title": "Toy collection"},
                      {
                        "id": "{{ids.CustomItemIds[0]}}", {{FirstVersion}},
                        "title": "Repair evening host", "subtitle": "Example Neighbourhood",
                        "start": "2018", "end": "2019-11",
                        "runs": [{"text": "Mended forty radios", "bold": false}]
                      }
                    ]
                  }
                ]
                """;
    }
}
