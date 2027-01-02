using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the routes that add, edit and delete a contact: what each stores and answers, which values they refuse,
/// and that an edit and a deletion never touch a contact the user did not see. The order of the contacts is proved by
/// <see cref="LibraryOrderTests"/>, and that another user gets nothing by a walk over every route.
/// </summary>
public sealed class ContactTests
{
    /// <summary>Gets the values that break a rule, with the field errors of each.</summary>
    public static TheoryData<string, string?, string?, string[]> WrongValues
    {
        get
        {
            return new()
            {
                { "Email", null, null, ["value Required"] },
                { "Phone", " ", null, ["value Required"] },
                { "Website", "", null, ["value Required"] },
                { "Email", "ada@example", null, ["value InvalidEmail"] },
                { "Phone", new string(c: '1', count: 51), null, ["value TooLong 50"] },
                { "Phone", "+34 \u0007 600", null, ["value Invalid"] },
                { "LinkedIn", "linkedin.example.test/ada", null, ["value Invalid"] },
                { "GitHub", "https://ada:secret@git.example.test", null, ["value Invalid"] },
                { "Website", $"https://example.test/{new string(c: 'a', count: 1000)}", null, ["value TooLong 1000"] },
                { "Phone", "+34 600 000 000", "Mobile", ["label Invalid"] },
                { "Other", "https://blog.example.test", null, ["label Required"] },
                { "Other", "https://blog.example.test", new string(c: 'b', count: 201), ["label TooLong 200"] },
                { "Other", "blog", " ", ["value Invalid", "label Required"] },
            };
        }
    }

    /// <summary>Gets addresses that run code or open something else than a web page.</summary>
    public static TheoryData<string, string> AddressesThatAreNoWebAddress
    {
        get
        {
            return new()
            {
                { "Website", "javascript:alert(1)" },
                { "LinkedIn", "javascript:alert(1)" },
                { "GitHub", "javascript:alert(1)" },
                { "Other", "javascript:alert(1)" },
                { "Website", "JaVaScRiPt:alert(1)" },
                { "Website", "  javascript:alert(1)" },
                { "Website", "java\nscript:alert(1)" },
                { "Website", "\u0001javascript:alert(1)" },
                { "Website", "javascript://example.test/%0Aalert(1)" },
                { "Website", "data:text/html,<script>alert(1)</script>" },
                { "Website", "vbscript:msgbox(1)" },
                { "Website", "file:///etc/passwd" },
                { "Website", "ftp://example.test" },
                { "Website", "mailto:ada@example.test" },
                { "Website", "//example.test" },
            };
        }
    }

    /// <summary>
    /// A new contact of each type answers 200 with the stored contact, its id and the version 1, and stands at the end
    /// of the contacts that the library then shows. A label that is left out is left out of the answer.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <param name="value">A value of the type.</param>
    /// <param name="label">The label, which only the last type has.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("Email", "ada.two@example.test", null)]
    [InlineData("Phone", "+34 600 000 000", null)]
    [InlineData("LinkedIn", "https://in.example.test/ada", null)]
    [InlineData("GitHub", "http://git.example.test/ada", null)]
    [InlineData("Website", "https://ada.example.test/?a=1#b", null)]
    [InlineData("Other", "https://talks.example.test", "Talks")]
    public async Task PostContact_EachType_AnswersTheStoredContact(string type, string value, string? label)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);

        LibraryAnswer added = await PostAsync(
                client: client,
                body: LibraryCalls.AddContactBody(
                        libraryId: filled.LibraryId,
                        type: type,
                        value: value,
                        label: label));
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);

        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        added.IsNoStore.ShouldBeTrue();
        Guid id = added.Body["id"].ShouldNotBeNull().GetValue<Guid>();
        id.Version.ShouldBe(expected: 7);
        var expected = new JsonObject
        {
            ["id"] = id,
            ["version"] = 1,
            ["createdAt"] = added.Body["createdAt"].ShouldNotBeNull().DeepClone(),
            ["type"] = type,
            ["value"] = value,
        };
        if (label is not null)
        {
            expected["label"] = label;
        }

        JsonNode.DeepEquals(node1: added.Body, node2: expected).ShouldBeTrue(customMessage: added.Text);
        JsonArray contacts = ContactsOf(library: library);
        IdsOf(contacts: contacts).ShouldBe(expected: [.. filled.ContactIds, id]);
        contacts[2].ShouldNotBeNull().ToJsonString().ShouldBe(expected: added.Body.ToJsonString());
    }

    /// <summary>
    /// The first thing a user saves may be a contact: the library starts with it, and needs no profile.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostContact_EmptyLibrary_StartsItWithOneChangeSet()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        LibraryAnswer added = await PostAsync(client: client, body: PhoneOf(libraryId: libraryId));

        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        IReadOnlyList<string> rows = await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId);
        StoredLibraryRows.CountOf(rows: rows, table: "library_item").ShouldBe(expected: 1);
        StoredLibraryRows.CountOf(rows: rows, table: "change_set").ShouldBe(expected: 1);
        StoredLibraryRows.CountOf(rows: rows, table: "change_entry").ShouldBe(expected: 1);
        StoredLibraryRows.CountOf(rows: rows, table: "profile").ShouldBe(expected: 0);
    }

    /// <summary>Values that break a rule answer 400 with every broken rule, and nothing is stored.</summary>
    /// <param name="type">The type.</param>
    /// <param name="value">The value, or nothing for a body without one.</param>
    /// <param name="label">The label, or nothing for a body without one.</param>
    /// <param name="expected">The field errors.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(WrongValues))]
    public async Task PostContact_WrongValues_Answers400WithTheFields(
            string type,
            string? value,
            string? label,
            string[] expected)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        LibraryAnswer answer = await PostAsync(
                client: client,
                body: LibraryCalls.AddContactBody(libraryId: libraryId, type: type, value: value, label: label));

        answer.ShouldNameTheFields(expected: expected);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId)).ShouldBeEmpty();
    }

    /// <summary>
    /// A contact with a link takes a web address only. An address that runs code, or that opens a file or a mail
    /// program, is refused by the add and by the edit, however it is written, and reaches no row of the library.
    /// </summary>
    /// <param name="type">A type with a link.</param>
    /// <param name="value">The address.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(AddressesThatAreNoWebAddress))]
    public async Task AddAndEdit_AddressThatIsNoWebAddress_Answers400AndStoresNothing(string type, string value)
    {
        string? label = string.Equals(a: type, b: "Other", comparisonType: StringComparison.Ordinal) ? "Blog" : null;
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer added = await PostAsync(
                client: client,
                body: LibraryCalls.AddContactBody(
                        libraryId: filled.LibraryId,
                        type: type,
                        value: value,
                        label: label));
        LibraryAnswer edited = await PutAsync(
                client: client,
                id: filled.ContactIds[1],
                body: LibraryCalls.EditContactBody(version: 1, type: type, value: value, label: label));

        added.ShouldNameTheFields(expected: ["value Invalid"]);
        edited.ShouldNameTheFields(expected: ["value Invalid"]);
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// A body that is not the one of the route answers 400 without a code, and nothing is stored: a type that is no
    /// name of the contract, <c>Unknown</c> included, a missing type, and a library id that is missing or is no id.
    /// </summary>
    /// <param name="members">The members of the body, with a place for the library id.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("\"libraryId\":\"{id}\",\"type\":\"Unknown\",\"value\":\"ada@example.test\"")]
    [InlineData("\"libraryId\":\"{id}\",\"type\":\"email\",\"value\":\"ada@example.test\"")]
    [InlineData("\"libraryId\":\"{id}\",\"type\":1,\"value\":\"ada@example.test\"")]
    [InlineData("\"libraryId\":\"{id}\",\"type\":null,\"value\":\"ada@example.test\"")]
    [InlineData("\"libraryId\":\"{id}\",\"value\":\"ada@example.test\"")]
    [InlineData("\"libraryId\":\"1\",\"type\":\"Email\",\"value\":\"ada@example.test\"")]
    [InlineData("\"type\":\"Email\",\"value\":\"ada@example.test\"")]
    public async Task PostContact_BodyDoesNotBind_Answers400WithoutACode(string members)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        LibraryAnswer answer = await PostAsync(
                client: client,
                body: BodyOf(members: members.Replace(
                        oldValue: "{id}",
                        newValue: libraryId.ToString(),
                        comparisonType: StringComparison.Ordinal)));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        answer.Code.ShouldBeNull();
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId)).ShouldBeEmpty();
    }

    /// <summary>
    /// A form that was opened for another account answers 404 with the code <c>NotFound</c> and stores nothing for
    /// either account. Wrong values are refused before that, so they tell nothing about the library.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostContact_LibraryOfAnotherAccount_Answers404()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpClient other = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        Guid otherId = await LibraryCalls.SignInNewAsync(factory: factory, client: other, email: OtherEmail);

        LibraryAnswer answer = await PostAsync(client: client, body: PhoneOf(libraryId: otherId));
        LibraryAnswer wrong = await PostAsync(
                client: client,
                body: LibraryCalls.AddContactBody(libraryId: otherId, type: "Email", value: "ada"));

        answer.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        answer.IsNoStore.ShouldBeTrue();
        wrong.ShouldNameTheFields(expected: ["value InvalidEmail"]);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId)).ShouldBeEmpty();
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: otherId)).ShouldBeEmpty();
    }

    /// <summary>
    /// A list of 200 contacts takes no more: the answer is 409 with the code <c>ListFull</c>, and nothing is stored.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostContact_FullList_Answers409ListFull()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        ItemSeed[] seeds = LibraryFiller.NewSeeds(count: LibraryLimits.MaxItemsInList);
        ContactValues phone = ContactValues.Check(type: ContactType.Phone, value: "+34 600 000 000", label: null)
                .Values.ShouldNotBeNull();
        await LibraryFiller.ChangeAsync(
                factory: factory,
                accountId: libraryId,
                action: ChangeAction.ContactAdded,
                change: library => seeds.Select(selector: seed => library.Add(seed: seed, values: phone))
                        .ToArray()[^1]);
        IReadOnlyList<string> before = await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId);

        LibraryAnswer answer = await PostAsync(client: client, body: PhoneOf(libraryId: libraryId));

        answer.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ListFull");
        StoredLibraryRows.CountOf(rows: before, table: "library_item").ShouldBe(expected: 200);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId)).ShouldBe(expected: before);
    }

    /// <summary>
    /// A library of 2,000 items takes no more, also when the list of the contacts is empty: the answer is 409 with the
    /// code <c>LibraryFull</c>, and nothing is stored.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostContact_FullLibrary_Answers409LibraryFull()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        ItemSeed[][] jobs =
        [
            .. LibraryFiller.NewSeeds(count: LibraryLimits.MaxItemsInLibrary).Chunk(size: LibraryLimits.MaxItemsInList),
        ];
        await LibraryFiller.ChangeAsync(
                factory: factory,
                accountId: libraryId,
                action: ChangeAction.JobAdded,
                change: library => jobs.Select(selector: job => AddFullJob(library: library, seeds: job))
                        .ToArray()[^1]);
        IReadOnlyList<string> before = await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId);

        LibraryAnswer answer = await PostAsync(client: client, body: PhoneOf(libraryId: libraryId));

        answer.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "LibraryFull");
        StoredLibraryRows.CountOf(rows: before, table: "library_item").ShouldBe(expected: 2000);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId)).ShouldBe(expected: before);
    }

    /// <summary>
    /// An edit with the version the user saw replaces every value, answers the next version and keeps the id, the
    /// moment the contact was made and the place. A label goes when the type has none.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutContact_SeenVersion_AnswersTheNextOneAndTheSameId()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        Guid id = filled.ContactIds[1];

        LibraryAnswer first = await PutAsync(
                client: client,
                id: id,
                body: LibraryCalls.EditContactBody(version: 1, type: "Website", value: "https://ada.example.test"));
        LibraryAnswer second = await PutAsync(
                client: client,
                id: id,
                body: LibraryCalls.EditContactBody(version: 2, type: "Phone", value: "600"));
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);

        first.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: first.Text);
        first.IsNoStore.ShouldBeTrue();
        first.ShouldHoldJson(expected: $$"""
                {
                  "id": "{{id}}", "version": 2, "createdAt": "{{LibraryCalls.MomentOfTheFiller}}",
                  "type": "Website", "value": "https://ada.example.test"
                }
                """);
        second.ShouldHoldJson(expected: $$"""
                {
                  "id": "{{id}}", "version": 3, "createdAt": "{{LibraryCalls.MomentOfTheFiller}}",
                  "type": "Phone", "value": "600"
                }
                """);
        JsonArray contacts = ContactsOf(library: library);
        IdsOf(contacts: contacts).ShouldBe(expected: filled.ContactIds);
        contacts[1].ShouldNotBeNull().ToJsonString().ShouldBe(expected: second.Body.ToJsonString());
    }

    /// <summary>
    /// An edit with another version than the stored one answers 409 with the code <c>ItemChanged</c> and changes
    /// nothing.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutContact_OlderVersion_Answers409()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        Guid id = filled.ContactIds[0];
        await PutAsync(
                client: client,
                id: id,
                body: LibraryCalls.EditContactBody(version: 1, type: "Email", value: "tab.one@example.test"));
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        foreach (int version in (int[])[1, 0, 3])
        {
            LibraryAnswer answer = await PutAsync(
                    client: client,
                    id: id,
                    body: LibraryCalls.EditContactBody(version: version, type: "Email", value: "two@example.test"));

            answer.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ItemChanged");
        }

        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// An edit with the values the contact already has answers 200 with the same version, and stores and records
    /// nothing.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutContact_TheSameValues_KeepsTheVersion()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer answer = await PutAsync(
                client: client,
                id: filled.ContactIds[0],
                body: LibraryCalls.EditContactBody(version: 1, type: "Email", value: " ada@example.test "));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: answer.Text);
        answer.Body["version"].ShouldNotBeNull().GetValue<int>().ShouldBe(expected: 1);
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// An id that is no Guid is an unknown path: the answer is 404 without a code, for the edit and for the deletion.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutContact_IdThatIsNoGuid_IsAnUnknownPath()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        await SignInAsync(factory: factory, client: client);

        LibraryAnswer edited = await LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Put,
                address: $"{ApiRoutes.LibraryContacts}/1",
                body: LibraryCalls.EditContactBody(version: 1, type: "Phone", value: "600"));
        LibraryAnswer deleted = await LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Delete,
                address: $"{ApiRoutes.LibraryContacts}/1?version=1");

        edited.StatusCode.ShouldBe(expected: HttpStatusCode.NotFound);
        edited.Code.ShouldBeNull();
        deleted.StatusCode.ShouldBe(expected: HttpStatusCode.NotFound);
        deleted.Code.ShouldBeNull();
    }

    /// <summary>
    /// A deletion with the version the user saw answers 204 without a body. The contact is out of the library, and the
    /// other one stays.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DeleteContact_SeenVersion_Answers204AndItIsGone()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);

        LibraryAnswer answer = await DeleteAsync(client: client, id: filled.ContactIds[0], version: 1);
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: answer.Text);
        answer.IsNoStore.ShouldBeTrue();
        answer.Text.ShouldBeEmpty();
        IdsOf(contacts: ContactsOf(library: library)).ShouldBe(expected: [filled.ContactIds[1]]);
    }

    /// <summary>
    /// A deletion with another version than the stored one answers 409 with the code <c>ItemChanged</c> and deletes
    /// nothing. The stored version then deletes it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DeleteContact_OlderVersion_Answers409()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        Guid id = filled.ContactIds[0];
        await PutAsync(
                client: client,
                id: id,
                body: LibraryCalls.EditContactBody(version: 1, type: "Email", value: "changed@example.test"));
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer answer = await DeleteAsync(client: client, id: id, version: 1);

        answer.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ItemChanged");
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
        LibraryAnswer deleted = await DeleteAsync(client: client, id: id, version: 2);
        deleted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: deleted.Text);
    }

    /// <summary>
    /// A contact that is deleted answers the next deletion and an edit as an id that nobody has: 404 with the code
    /// <c>NotFound</c> and no difference that a caller can see.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DeleteContact_Twice_Answers404()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        Guid id = filled.ContactIds[0];
        await DeleteAsync(client: client, id: id, version: 1);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);
        JsonObject edit = LibraryCalls.EditContactBody(version: 1, type: "Phone", value: "600");

        LibraryAnswer deleted = await DeleteAsync(client: client, id: id, version: 1);
        LibraryAnswer unknown = await DeleteAsync(client: client, id: Guid.NewGuid(), version: 1);
        LibraryAnswer editOfTheDeleted = await PutAsync(client: client, id: id, body: edit);
        LibraryAnswer editOfTheUnknown = await PutAsync(client: client, id: Guid.NewGuid(), body: edit);

        deleted.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        deleted.WithoutTheTraceId().ShouldBe(expected: unknown.WithoutTheTraceId());
        editOfTheDeleted.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        editOfTheDeleted.WithoutTheTraceId().ShouldBe(expected: editOfTheUnknown.WithoutTheTraceId());
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// A deletion that does not say which version the user saw, or names one that is no number, answers 400 without a
    /// code and deletes nothing. The answer has the header of the group, so the filters of the group ran: such a call
    /// takes a permit of the limit.
    /// </summary>
    /// <param name="query">The query of the address.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("")]
    [InlineData("?version=")]
    [InlineData("?version=one")]
    [InlineData("?version=1.5")]
    [InlineData("?version=99999999999")]
    public async Task DeleteContact_WithoutAVersion_Answers400(string query)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer answer = await LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Delete,
                address: LibraryCalls.AddressOf(list: ApiRoutes.LibraryContacts, id: filled.ContactIds[0]) + query);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        answer.Code.ShouldBeNull();
        answer.IsNoStore.ShouldBeTrue();
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// A change of a session whose account is gone answers 401 with the code <c>NotSignedIn</c> and deletes the cookie,
    /// when the route answers an item and when it answers none.
    /// </summary>
    /// <param name="deletes">Whether the change is a deletion, which answers no item, or an add.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ChangeContact_AccountIsGone_Answers401AndEndsTheSession(bool deletes)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        await LibraryCalls.RemoveAccountAsync(factory: factory, accountId: filled.LibraryId);

        LibraryAnswer answer = deletes
                ? await DeleteAsync(client: client, id: filled.ContactIds[0], version: 1)
                : await PostAsync(client: client, body: PhoneOf(libraryId: filled.LibraryId));

        answer.ShouldRefuse(statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
        answer.EndsTheSession.ShouldBeTrue();
    }

    /// <summary>
    /// A change of a session that names no account answers 401 with the code <c>NotSignedIn</c> and deletes the cookie,
    /// when the route answers an item and when it answers none.
    /// </summary>
    /// <param name="deletes">Whether the change is a deletion, which answers no item, or an add.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ChangeContact_SessionNamesNoAccount_Answers401AndEndsTheSession(bool deletes)
    {
        await using var factory = new ResumeApiFactory(testServices: SessionWithoutAccount.AddTo);
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);

        LibraryAnswer answer = deletes
                ? await DeleteAsync(client: client, id: filled.ContactIds[0], version: 1)
                : await PostAsync(client: client, body: PhoneOf(libraryId: filled.LibraryId));

        answer.ShouldRefuse(statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
        answer.EndsTheSession.ShouldBeTrue();
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";

    private static Task<LibraryFiller.Filled> SignInAsync(ResumeApiFactory factory, HttpClient client)
    {
        return LibraryFiller.SignInWithALibraryAsync(factory: factory, client: client, email: Email);
    }

    private static Task<IReadOnlyList<string>> ReadRowsAsync(ResumeApiFactory factory, LibraryFiller.Filled filled)
    {
        return StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId);
    }

    /// <summary>Adds a job with a role for every seed after the first one, and gives the result of the last.</summary>
    private static LibraryChangeResult AddFullJob(UserLibrary library, ItemSeed[] seeds)
    {
        RoleValues role = RoleValues.Check(title: "Lead", start: "2020", end: null, location: null)
                .Values.ShouldNotBeNull();
        LibraryFiller.AddJob(library: library, job: seeds[0], role: seeds[1], company: "Full Ltd");
        return seeds.Skip(count: 2)
                .Select(selector: seed => library.Add(parentId: seeds[0].Id, seed: seed, values: role))
                .ToArray()[^1];
    }

    private static JsonObject PhoneOf(Guid libraryId)
    {
        return LibraryCalls.AddContactBody(libraryId: libraryId, type: "Phone", value: "+34 600 000 000");
    }

    private static JsonObject BodyOf(string members)
    {
        return JsonNode.Parse(json: $"{{{members}}}").ShouldNotBeNull().AsObject();
    }

    private static Task<LibraryAnswer> PostAsync(HttpClient client, JsonObject body)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Post,
                address: ApiRoutes.LibraryContacts,
                body: body);
    }

    private static Task<LibraryAnswer> PutAsync(HttpClient client, Guid id, JsonObject body)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Put,
                address: LibraryCalls.AddressOf(list: ApiRoutes.LibraryContacts, id: id),
                body: body);
    }

    private static Task<LibraryAnswer> DeleteAsync(HttpClient client, Guid id, int version)
    {
        return LibraryCalls.DeleteAsync(client: client, list: ApiRoutes.LibraryContacts, id: id, version: version);
    }

    private static JsonArray ContactsOf(LibraryAnswer library)
    {
        return library.Body["contacts"].ShouldNotBeNull().AsArray();
    }

    private static Guid[] IdsOf(JsonArray contacts)
    {
        return [.. contacts.Select(selector: contact => contact?["id"]?.GetValue<Guid>()).OfType<Guid>()];
    }
}
