using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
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
    /// A user who saved nothing gets 200 with the id of the library and two empty lists. The profile is left out.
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
        answer.Text.ShouldBe(expected: $$"""{"libraryId":"{{accountId}}","contacts":[],"jobs":[]}""");
    }

    /// <summary>
    /// A full library is answered whole, with every kind in the order its user gave it and not in the order in which
    /// the items were made. Each item has its id and its version, and a value that is not there is left out.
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

        turned.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        answer.ShouldHoldJson(expected: TurnedLibrary(accountId: accountId, ids: ids));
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
                change: library => library.AddContact(seed: seed, values: values));

        LibraryAnswer answer = await LibraryCalls.GetLibraryAsync(client: client);

        answer.Body["contacts"]?[0]?["type"]?.GetValue<string>().ShouldBe(expected: expected);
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

    private static LibraryChangeResult TurnEveryList(UserLibrary library, LibraryFiller.Filled ids)
    {
        library.Order<Contact>(parentId: null, ids: [.. ids.ContactIds.Reverse()]);
        library.Order<Job>(parentId: null, ids: [.. ids.JobIds.Reverse()]);
        library.Order<Role>(parentId: ids.JobIds[0], ids: [ids.RoleIds[1], ids.RoleIds[0]]);
        return library.Order<Bullet>(parentId: ids.RoleIds[0], ids: [.. ids.BulletIds.Reverse()]);
    }

    /// <summary>Gives the library of the filler as JSON, with every list turned round.</summary>
    private static string TurnedLibrary(Guid accountId, LibraryFiller.Filled ids)
    {
        return $$"""
                {
                  "libraryId": "{{accountId}}",
                  "profile": {"version": 1, "fullName": "Ada Example", "location": "Madrid"},
                  "contacts": [
                    {
                      "id": "{{ids.ContactIds[1]}}", "version": 1,
                      "type": "Other", "value": "https://blog.example.test", "label": "Blog"
                    },
                    {"id": "{{ids.ContactIds[0]}}", "version": 1, "type": "Email", "value": "ada@example.test"}
                  ],
                  "jobs": [
                    {
                      "id": "{{ids.JobIds[1]}}", "version": 1,
                      "company": "Second Ltd", "description": "Makes examples",
                      "roles": [
                        {
                          "id": "{{ids.RoleIds[2]}}", "version": 1, "title": "Engineer",
                          "start": "2020", "end": "2021-03", "location": "Example City", "bullets": []
                        }
                      ]
                    },
                    {
                      "id": "{{ids.JobIds[0]}}", "version": 1,
                      "company": "First Ltd", "description": "Makes examples",
                      "roles": [
                        {
                          "id": "{{ids.RoleIds[1]}}", "version": 1, "title": "Lead",
                          "start": "2020", "end": "2021-03", "location": "Example City", "bullets": []
                        },
                        {
                          "id": "{{ids.RoleIds[0]}}", "version": 1, "title": "Engineer",
                          "start": "2020", "end": "2021-03", "location": "Example City",
                          "bullets": [
                            {
                              "id": "{{ids.BulletIds[1]}}", "version": 1,
                              "runs": [{"text": "Kept it", "bold": false}]
                            },
                            {
                              "id": "{{ids.BulletIds[0]}}", "version": 1,
                              "runs": [
                                {"text": "Built \"it\" with ", "bold": false},
                                {"text": "José", "bold": true, "link": "https://example.test/it"}
                              ]
                            }
                          ]
                        }
                      ]
                    }
                  ]
                }
                """;
    }
}
