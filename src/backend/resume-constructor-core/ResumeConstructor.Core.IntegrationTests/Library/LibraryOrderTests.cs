using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// Proofs of the routes that put a list of the library into another order, each proof for every list. An order holds
/// only when it names exactly the items of the stored list: then the items move and nothing else about them changes.
/// </summary>
public sealed class LibraryOrderTests
{
    /// <summary>
    /// An order answers 204 without a body, and the library then shows the list in it. Every item keeps its id, its
    /// version and its values. The move is one change set.
    /// </summary>
    /// <param name="list">The list, as the address and the library name it.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(Contacts)]
    [InlineData(Jobs)]
    [InlineData(Roles)]
    [InlineData(Bullets)]
    public async Task PutOrder_NewOrder_Answers204AndMovesTheItemsOnly(string list)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        (LibraryFiller.Filled filled, Guid[] ids) = await SignInAsync(factory: factory, client: client, list: list);
        string address = AddressOf(filled: filled, list: list);
        IReadOnlyList<string> rows = await StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId);
        string[] items = await ReadAsync(client: client, list: list);

        LibraryAnswer answer = await PutOrderAsync(client: client, address: address, ids: [ids[2], ids[0], ids[1]]);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: answer.Text);
        answer.IsNoStore.ShouldBeTrue();
        answer.Text.ShouldBeEmpty();
        (await ReadAsync(client: client, list: list)).ShouldBe(expected: [items[2], items[0], items[1]]);
        IReadOnlyList<string> after = await StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId);
        StoredLibraryRows.CountOf(rows: after, table: "change_set").ShouldBe(
                expected: StoredLibraryRows.CountOf(rows: rows, table: "change_set") + 1);
    }

    /// <summary>The order the list already has answers 204, and stores and records nothing.</summary>
    /// <param name="list">The list, as the address and the library name it.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(Contacts)]
    [InlineData(Jobs)]
    [InlineData(Roles)]
    [InlineData(Bullets)]
    public async Task PutOrder_TheSameOrder_Answers204AndWritesNoChangeSet(string list)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        (LibraryFiller.Filled filled, Guid[] ids) = await SignInAsync(factory: factory, client: client, list: list);
        string address = AddressOf(filled: filled, list: list);
        Guid[] order = [ids[1], ids[2], ids[0]];
        await PutOrderAsync(client: client, address: address, ids: order);
        IReadOnlyList<string> before = await StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId);

        LibraryAnswer answer = await PutOrderAsync(client: client, address: address, ids: order);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: answer.Text);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId)).ShouldBe(expected: before);
    }

    /// <summary>
    /// An order that leaves out an item, such as one that was added meanwhile, answers 409 with the code
    /// <c>OrderChanged</c> and moves nothing.
    /// </summary>
    /// <param name="list">The list, as the address and the library name it.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(Contacts)]
    [InlineData(Jobs)]
    [InlineData(Roles)]
    [InlineData(Bullets)]
    public async Task PutOrder_OneLeftOut_Answers409AndMovesNothing(string list)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        (LibraryFiller.Filled filled, Guid[] ids) = await SignInAsync(factory: factory, client: client, list: list);
        string address = AddressOf(filled: filled, list: list);
        IReadOnlyList<string> before = await StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId);

        LibraryAnswer answer = await PutOrderAsync(client: client, address: address, ids: [ids[1], ids[0]]);

        answer.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "OrderChanged");
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId)).ShouldBe(expected: before);
    }

    /// <summary>
    /// An order with an id that nobody has, one of another user, one that is deleted, and one of an item that stands in
    /// another list answers 404 with the code <c>NotFound</c> and moves nothing, in the place of an item and beside all
    /// of them. A caller can see no difference between these answers.
    /// </summary>
    /// <param name="list">The list, as the address and the library name it.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(Contacts)]
    [InlineData(Jobs)]
    [InlineData(Roles)]
    [InlineData(Bullets)]
    public async Task PutOrder_IdThatIsNotInTheList_Answers404AndMovesNothing(string list)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpClient other = factory.CreateClient();
        (LibraryFiller.Filled filled, Guid[] ids) = await SignInAsync(factory: factory, client: client, list: list);
        string address = AddressOf(filled: filled, list: list);
        LibraryFiller.Filled foreign = await LibraryFiller.SignInWithALibraryAsync(
                factory: factory,
                client: other,
                email: OtherEmail);
        LibraryAnswer deleted = await LibraryCalls.DeleteAsync(
                client: client,
                list: $"{ApiRoutes.Library}/{list}",
                id: ids[2],
                version: 1);
        deleted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: deleted.Text);
        Guid[] others = await IdsOfOtherListsAsync(client: client, filled: filled, list: list);
        IReadOnlyList<string> before = await StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId);
        List<string> answers = [];

        foreach (Guid id in (Guid[])[Guid.NewGuid(), IdsOf(filled: foreign, list: list)[0], ids[2], .. others])
        {
            LibraryAnswer inThePlace = await PutOrderAsync(client: client, address: address, ids: [id, ids[0]]);
            LibraryAnswer beside = await PutOrderAsync(client: client, address: address, ids: [ids[1], id, ids[0]]);

            inThePlace.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
            beside.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
            answers.AddRange(collection: [inThePlace.WithoutTheTraceId(), beside.WithoutTheTraceId()]);
        }

        answers.Distinct(comparer: StringComparer.Ordinal).ShouldHaveSingleItem();
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId)).ShouldBe(expected: before);
    }

    /// <summary>
    /// A list of ids that can be no order answers 400 with a field error on <c>ids</c> and moves nothing: an id that
    /// stands twice, no id, and more ids than a list can hold.
    /// </summary>
    /// <param name="list">The list, as the address and the library name it.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(Contacts)]
    [InlineData(Jobs)]
    [InlineData(Roles)]
    [InlineData(Bullets)]
    public async Task PutOrder_IdsThatAreNoOrder_Answers400WithTheField(string list)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        (LibraryFiller.Filled filled, Guid[] ids) = await SignInAsync(factory: factory, client: client, list: list);
        string address = AddressOf(filled: filled, list: list);
        IReadOnlyList<string> before = await StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId);

        LibraryAnswer twice = await PutOrderAsync(
                client: client,
                address: address,
                ids: [ids[0], ids[1], ids[2], ids[0]]);
        LibraryAnswer empty = await PutOrderAsync(client: client, address: address, ids: []);
        LibraryAnswer tooLong = await PutOrderAsync(
                client: client,
                address: address,
                ids: [.. Enumerable.Range(start: 0, count: 201).Select(selector: _ => Guid.NewGuid())]);

        twice.ShouldNameTheFields(expected: ["ids Invalid"]);
        empty.ShouldNameTheFields(expected: ["ids Invalid"]);
        tooLong.ShouldNameTheFields(expected: ["ids TooLong 200"]);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId)).ShouldBe(expected: before);
    }

    /// <summary>
    /// A body without a list of ids answers 400 without a code: no list, a list that is nothing, and a list with
    /// something that is no id.
    /// </summary>
    /// <param name="list">The list, as the address and the library name it.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(Contacts)]
    [InlineData(Jobs)]
    [InlineData(Roles)]
    [InlineData(Bullets)]
    public async Task PutOrder_BodyDoesNotBind_Answers400WithoutACode(string list)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        (LibraryFiller.Filled filled, _) = await SignInAsync(factory: factory, client: client, list: list);

        foreach (string body in (string[])["{}", """{"ids":null}""", """{"ids":["1"]}""", """{"ids":[null]}"""])
        {
            LibraryAnswer answer = await LibraryCalls.SendAsync(
                    client: client,
                    method: HttpMethod.Put,
                    address: $"{AddressOf(filled: filled, list: list)}/order",
                    body: JsonNode.Parse(json: body).ShouldNotBeNull().AsObject());

            answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest, customMessage: body);
            answer.Code.ShouldBeNull(customMessage: body);
        }
    }

    private const string Contacts = "contacts";
    private const string Jobs = "jobs";
    private const string Roles = "roles";
    private const string Bullets = "bullets";
    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";

    /// <summary>Signs a new user in and gives the library, and the ids of a list of three items.</summary>
    private static async Task<(LibraryFiller.Filled Filled, Guid[] Ids)> SignInAsync(
            ResumeApiFactory factory,
            HttpClient client,
            string list)
    {
        LibraryFiller.Filled filled = await LibraryFiller.SignInWithALibraryAsync(
                factory: factory,
                client: client,
                email: Email);
        LibraryAnswer added = await LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Post,
                address: AddressOf(filled: filled, list: list),
                body: NewItemOf(list: list, libraryId: filled.LibraryId));
        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        Guid addedId = added.Body["id"].ShouldNotBeNull().GetValue<Guid>();
        return (filled, [.. IdsOf(filled: filled, list: list), addedId]);
    }

    /// <summary>
    /// Gives the address of a list. The roles are those of the first job, and the bullets those of its first role.
    /// </summary>
    private static string AddressOf(LibraryFiller.Filled filled, string list)
    {
        return list switch
        {
            Contacts => ApiRoutes.LibraryContacts,
            Jobs => ApiRoutes.LibraryJobs,
            Roles => LibraryCalls.RolesOf(jobId: filled.JobIds[0]),
            Bullets => LibraryCalls.BulletsOf(roleId: filled.RoleIds[0]),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(list)),
        };
    }

    private static IReadOnlyList<Guid> IdsOf(LibraryFiller.Filled filled, string list)
    {
        return list switch
        {
            Contacts => filled.ContactIds,
            Jobs => filled.JobIds,
            Roles => [.. filled.RoleIds.Take(count: 2)],
            Bullets => filled.BulletIds,
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(list)),
        };
    }

    /// <summary>
    /// Gives items of the same library that do not stand in a list: for the roles and the bullets one of the same kind
    /// under another parent, and for every list one of another kind.
    /// </summary>
    private static async Task<Guid[]> IdsOfOtherListsAsync(HttpClient client, LibraryFiller.Filled filled, string list)
    {
        if (string.Equals(a: list, b: Roles, comparisonType: StringComparison.Ordinal))
        {
            return [filled.RoleIds[2], filled.BulletIds[0]];
        }

        if (!string.Equals(a: list, b: Bullets, comparisonType: StringComparison.Ordinal))
        {
            return [filled.RoleIds[0]];
        }

        LibraryAnswer added = await LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Post,
                address: LibraryCalls.BulletsOf(roleId: filled.RoleIds[1]),
                body: NewItemOf(list: Bullets, libraryId: filled.LibraryId));
        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        return [added.Body["id"].ShouldNotBeNull().GetValue<Guid>(), filled.RoleIds[0]];
    }

    private static JsonObject NewItemOf(string list, Guid libraryId)
    {
        return list switch
        {
            Contacts => LibraryCalls.AddContactBody(libraryId: libraryId, type: "Phone", value: "+34 600 000 000"),
            Jobs => LibraryCalls.AddJobBody(
                    libraryId: libraryId,
                    company: "Third Ltd",
                    role: LibraryCalls.RoleBody(title: "Engineer", start: "2022")),
            Roles => LibraryCalls.RoleBody(title: "Architect", start: "2022"),
            Bullets => LibraryCalls.AddBulletBody(runs: LibraryCalls.Run(text: "Added it")),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(list)),
        };
    }

    private static Task<LibraryAnswer> PutOrderAsync(HttpClient client, string address, Guid[] ids)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Put,
                address: $"{address}/order",
                body: LibraryCalls.OrderBody(ids: ids));
    }

    /// <summary>Gives the items of a list as the library shows them, each whole.</summary>
    private static async Task<string[]> ReadAsync(HttpClient client, string list)
    {
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);
        JsonNode? items = list switch
        {
            Roles => library.Body[Jobs]?[0]?[Roles],
            Bullets => library.Body[Jobs]?[0]?[Roles]?[0]?[Bullets],
            _ => library.Body[list],
        };
        return
        [
            .. items.ShouldNotBeNull().AsArray()
                    .Select(selector: item => item.ShouldNotBeNull().ToJsonString()),
        ];
    }
}
