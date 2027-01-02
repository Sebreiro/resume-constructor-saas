using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// The proofs that every section with items of its own needs beside those of <see cref="SectionProofs"/>: a group takes
/// equal items, may be empty, and takes its items along when it is deleted, and an item stands under a group of its
/// user and stays there. The class of a section, such as <see cref="SkillTests"/>, calls these with its
/// <see cref="Section"/>. In a full library the first group has two items and the second one has none.
/// </summary>
internal static class GroupProofs
{
    /// <summary>
    /// Adds the same item twice to the empty group. Both are answered and shown as two items, in the order of the adds.
    /// An edit of the second one leaves the first one as it was, an order turns the two round, and the deletion of one
    /// of them leaves the other. The items of the other group do not change in all of this.
    /// </summary>
    /// <param name="section">The section.</param>
    /// <param name="values">The values that both items have.</param>
    /// <param name="others">The values of the edit.</param>
    /// <returns>A task that completes when the proof has run.</returns>
    internal static async Task ShouldKeepEqualItemsApartAsync(Section section, JsonObject values, JsonObject others)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client, email: Email);
        string address = section.AddressOfItemsIn(section.IdsOfGroups(filled: filled)[1]);
        string[] ofTheOtherGroup = await ReadItemsAsync(client: client, section: section, group: 0);

        LibraryAnswer first = await PostAsync(client: client, address: address, values: values);
        LibraryAnswer second = await PostAsync(client: client, address: address, values: values);
        string[] added = await ReadItemsAsync(client: client, section: section, group: 1);
        LibraryAnswer edited = await PutAsync(
                client: client,
                address: LibraryCalls.AddressOf(list: section.ItemList.AddressOfItems, id: IdOf(answer: second)),
                body: LibraryBodies.Edit(version: 1, values: others));
        string[] afterTheEdit = await ReadItemsAsync(client: client, section: section, group: 1);
        LibraryAnswer turned = await PutAsync(
                client: client,
                address: $"{address}/order",
                body: LibraryCalls.OrderBody(ids: [IdOf(answer: second), IdOf(answer: first)]));
        string[] afterTheOrder = await ReadItemsAsync(client: client, section: section, group: 1);
        LibraryAnswer deleted = await LibraryCalls.DeleteAsync(
                client: client,
                list: section.ItemList.AddressOfItems,
                id: IdOf(answer: first),
                version: 1);

        IdOf(answer: second).ShouldNotBe(expected: IdOf(answer: first));
        added.ShouldBe(expected: [TextOf(answer: first), TextOf(answer: second)]);
        edited.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: edited.Text);
        afterTheEdit.ShouldBe(expected: [TextOf(answer: first), TextOf(answer: edited)]);
        turned.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: turned.Text);
        afterTheOrder.ShouldBe(expected: [TextOf(answer: edited), TextOf(answer: first)]);
        deleted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: deleted.Text);
        (await ReadItemsAsync(client: client, section: section, group: 1)).ShouldBe(expected: [TextOf(answer: edited)]);
        (await ReadItemsAsync(client: client, section: section, group: 0)).ShouldBe(expected: ofTheOtherGroup);
    }

    /// <summary>
    /// Deletes every item of the first group, the last one too. Each deletion answers 204, and the library then shows
    /// the group as it was, with an empty list. It takes a new item.
    /// </summary>
    /// <param name="section">The section.</param>
    /// <param name="values">The values of the new item.</param>
    /// <returns>A task that completes when the proof has run.</returns>
    internal static async Task ShouldStayWithoutItemsAsync(Section section, JsonObject values)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client, email: Email);
        JsonObject expected = (await ReadGroupsAsync(client: client, section: section))[0];
        expected[section.NameOfItems] = new JsonArray();

        foreach (Guid id in section.ItemList.IdsOf(filled))
        {
            LibraryAnswer deleted = await LibraryCalls.DeleteAsync(
                    client: client,
                    list: section.ItemList.AddressOfItems,
                    id: id,
                    version: 1);
            deleted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: deleted.Text);
        }

        JsonObject empty = (await ReadGroupsAsync(client: client, section: section))[0];
        LibraryAnswer added = await PostAsync(
                client: client,
                address: section.AddressOfItemsIn(section.IdsOfGroups(filled: filled)[0]),
                values: values);

        empty.ToJsonString().ShouldBe(expected: expected.ToJsonString());
        (await ReadItemsAsync(client: client, section: section, group: 0)).ShouldBe(expected: [TextOf(answer: added)]);
    }

    /// <summary>
    /// Deletes the first group. The answer is 204, and the library shows the other group only. One change set holds the
    /// group and its two items, and an edit of such an item is answered as one of an item that never was.
    /// </summary>
    /// <param name="section">The section.</param>
    /// <param name="values">The values of the edit.</param>
    /// <returns>A task that completes when the proof has run.</returns>
    internal static async Task ShouldTakeTheItemsAlongAsync(Section section, JsonObject values)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client, email: Email);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer deleted = await LibraryCalls.DeleteAsync(
                client: client,
                list: section.GroupList.AddressOfItems,
                id: section.IdsOfGroups(filled: filled)[0],
                version: 1);

        deleted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: deleted.Text);
        deleted.Text.ShouldBeEmpty();
        (await ReadGroupsAsync(client: client, section: section)).ShouldHaveSingleItem()["id"]
                .ShouldNotBeNull().GetValue<Guid>()
                .ShouldBe(expected: section.IdsOfGroups(filled: filled)[1]);
        IReadOnlyList<string> after = await ReadRowsAsync(factory: factory, filled: filled);
        foreach ((string table, int more) in ((string, int)[])[("change_set", 1), ("change_entry", 3)])
        {
            StoredLibraryRows.CountOf(rows: after, table: table).ShouldBe(
                    expected: StoredLibraryRows.CountOf(rows: before, table: table) + more,
                    customMessage: table);
        }

        List<string> answers = [];
        foreach (Guid id in (Guid[])[.. section.ItemList.IdsOf(filled), Guid.NewGuid()])
        {
            LibraryAnswer edited = await PutAsync(
                    client: client,
                    address: LibraryCalls.AddressOf(list: section.ItemList.AddressOfItems, id: id),
                    body: LibraryBodies.Edit(version: 1, values: CopyOf(values: values)));
            edited.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
            answers.Add(item: edited.WithoutTheTraceId());
        }

        answers.Distinct(comparer: StringComparer.Ordinal).ShouldHaveSingleItem();
    }

    /// <summary>
    /// Adds an item, and orders the two stored ones, under an id that names no group of the user: a group of another
    /// user, a stored item of each other kind that the section names, an item of a group, a group that was deleted, and
    /// an id of nobody. All adds get one answer and all orders get one, each the common 404, and neither library is
    /// changed.
    /// </summary>
    /// <param name="section">The section.</param>
    /// <param name="values">The values of the item.</param>
    /// <returns>A task that completes when the proof has run.</returns>
    internal static async Task ShouldRefuseEveryOtherParentAsync(Section section, JsonObject values)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpClient other = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client, email: Email);
        LibraryFiller.Filled foreign = await SignInAsync(factory: factory, client: other, email: OtherEmail);
        Guid deletedId = section.IdsOfGroups(filled: filled)[1];
        LibraryAnswer deleted = await LibraryCalls.DeleteAsync(
                client: client,
                list: section.GroupList.AddressOfItems,
                id: deletedId,
                version: 1);
        deleted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: deleted.Text);
        Guid[] parents =
        [
            section.IdsOfGroups(filled: foreign)[0],
            .. section.IdsOfOtherKinds(filled),
            section.ItemList.IdsOf(filled)[0],
            deletedId,
            Guid.NewGuid(),
        ];
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);
        IReadOnlyList<string> foreignBefore = await ReadRowsAsync(factory: factory, filled: foreign);
        List<string> adds = [];
        List<string> orders = [];

        foreach (string address in parents.Select(selector: section.AddressOfItemsIn))
        {
            LibraryAnswer added = await PostAsync(client: client, address: address, values: values);
            LibraryAnswer ordered = await PutAsync(
                    client: client,
                    address: $"{address}/order",
                    body: LibraryCalls.OrderBody(ids: [.. section.ItemList.IdsOf(filled).Reverse()]));
            added.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
            ordered.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
            adds.Add(item: added.WithoutTheTraceId());
            orders.Add(item: ordered.WithoutTheTraceId());
        }

        adds.Distinct(comparer: StringComparer.Ordinal).ShouldHaveSingleItem();
        orders.Distinct(comparer: StringComparer.Ordinal).ShouldHaveSingleItem();
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
        (await ReadRowsAsync(factory: factory, filled: foreign)).ShouldBe(expected: foreignBefore);
    }

    /// <summary>
    /// Edits an item of the first group with a body that also names the second one, by each name that a parent could
    /// have. The contract takes no parent there, so the values are stored and the item stays in its group.
    /// </summary>
    /// <param name="section">The section.</param>
    /// <param name="values">The values of the edit.</param>
    /// <returns>A task that completes when the proof has run.</returns>
    internal static async Task ShouldStayInTheGroupAsync(Section section, JsonObject values)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client, email: Email);
        string[] before = await ReadItemsAsync(client: client, section: section, group: 0);
        JsonObject body = LibraryBodies.Edit(version: 1, values: CopyOf(values: values));
        foreach (string name in (string[])[section.NameOfGroupId, "parentId"])
        {
            body[name] = section.IdsOfGroups(filled: filled)[1];
        }

        LibraryAnswer edited = await PutAsync(
                client: client,
                address: LibraryCalls.AddressOf(
                        list: section.ItemList.AddressOfItems,
                        id: section.ItemList.IdsOf(filled)[0]),
                body: body);

        edited.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: edited.Text);
        (await ReadItemsAsync(client: client, section: section, group: 0)).ShouldBe(
                expected: [TextOf(answer: edited), before[1]]);
        (await ReadItemsAsync(client: client, section: section, group: 1)).ShouldBeEmpty();
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";

    private static Task<LibraryFiller.Filled> SignInAsync(ResumeApiFactory factory, HttpClient client, string email)
    {
        return LibraryFiller.SignInWithALibraryAsync(factory: factory, client: client, email: email);
    }

    private static Task<IReadOnlyList<string>> ReadRowsAsync(ResumeApiFactory factory, LibraryFiller.Filled filled)
    {
        return StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId);
    }

    private static Task<LibraryAnswer> PostAsync(HttpClient client, string address, JsonObject values)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Post,
                address: address,
                body: CopyOf(values: values));
    }

    private static Task<LibraryAnswer> PutAsync(HttpClient client, string address, JsonObject body)
    {
        return LibraryCalls.SendAsync(client: client, method: HttpMethod.Put, address: address, body: body);
    }

    /// <summary>Gives the groups as the library shows them, each with its items.</summary>
    private static async Task<JsonObject[]> ReadGroupsAsync(HttpClient client, Section section)
    {
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);
        return
        [
            .. section.GroupList.ReadFrom(library: library.Body)
                    .Select(selector: group => group.ShouldNotBeNull().AsObject()),
        ];
    }

    /// <summary>Gives the items of one group as the library shows them, each whole.</summary>
    private static async Task<string[]> ReadItemsAsync(HttpClient client, Section section, int group)
    {
        JsonObject[] groups = await ReadGroupsAsync(client: client, section: section);
        return
        [
            .. groups[group][section.NameOfItems].ShouldNotBeNull().AsArray()
                    .Select(selector: item => item.ShouldNotBeNull().ToJsonString()),
        ];
    }

    private static Guid IdOf(LibraryAnswer answer)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: answer.Text);
        return answer.Body["id"].ShouldNotBeNull().GetValue<Guid>();
    }

    private static string TextOf(LibraryAnswer answer)
    {
        return answer.Body.ToJsonString();
    }

    private static JsonObject CopyOf(JsonObject values)
    {
        return values.DeepClone().AsObject();
    }

    /// <summary>A section of the library with items of its own.</summary>
    internal sealed record Section
    {
        /// <summary>Gets the name of the list of the groups in <see cref="LibraryLists"/>.</summary>
        internal required string Groups { get; init; }

        /// <summary>Gets the name of the list of the items of the first group there.</summary>
        internal required string Items { get; init; }

        /// <summary>Gets the name that the id of a group has in an address.</summary>
        internal required string NameOfGroupId { get; init; }

        /// <summary>Gets what gives the address of the items of a group, from the id of the group.</summary>
        internal required Func<Guid, string> AddressOfItemsIn { get; init; }

        /// <summary>Gets what gives the ids of stored items of other kinds, among them one that holds a list.</summary>
        internal required Func<LibraryFiller.Filled, IReadOnlyList<Guid>> IdsOfOtherKinds { get; init; }

        /// <summary>Gets the entry of the groups.</summary>
        internal LibraryLists.Entry GroupList
        {
            get { return LibraryLists.Find(name: Groups); }
        }

        /// <summary>Gets the entry of the items.</summary>
        internal LibraryLists.Entry ItemList
        {
            get { return LibraryLists.Find(name: Items); }
        }

        /// <summary>Gets the name of the items in the answer of a group.</summary>
        internal string NameOfItems
        {
            get { return ItemList.PathInAnswer[^1]; }
        }

        /// <summary>Gives the ids of the two groups of a full library.</summary>
        /// <param name="filled">The library.</param>
        /// <returns>The ids.</returns>
        internal IReadOnlyList<Guid> IdsOfGroups(LibraryFiller.Filled filled)
        {
            return GroupList.IdsOf(filled);
        }
    }
}
