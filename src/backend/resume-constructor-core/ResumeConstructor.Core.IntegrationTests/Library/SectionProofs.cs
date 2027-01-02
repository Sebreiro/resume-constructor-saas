using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;

namespace ResumeConstructor.Core.IntegrationTests.Library;

/// <summary>
/// The proofs that every kind of a section of the library needs for its own values: that they are kept, and that wrong
/// ones are refused at their fields. The class of a kind, such as <see cref="SpokenLanguageTests"/>, holds the values
/// and calls these with the name of its list in <see cref="LibraryLists"/>.
/// </summary>
internal static class SectionProofs
{
    /// <summary>
    /// Adds an item and then edits the first item of the list to the same values. Both answer 200 with exactly the
    /// values that are kept, beside the id, the version and the moment the item was made. An item that holds a list of
    /// its own is answered with it: a new one with an empty list, and the edited one with its two items as they were.
    /// The library then shows both answers, the new item last and the edited one in its place. The same edit once more
    /// stores nothing and keeps the version.
    /// </summary>
    /// <param name="list">The name of the list.</param>
    /// <param name="sent">The values of the item as JSON.</param>
    /// <param name="kept">The values the answers hold as JSON; nothing when they are the sent ones.</param>
    /// <returns>A task that completes when the proof has run.</returns>
    internal static async Task ShouldKeepAsync(string list, string sent, string? kept = null)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryLists.Entry entry = LibraryLists.Find(name: list);
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        LibraryAnswer before = await LibraryCalls.GetLibraryAsync(client: client);
        (JsonObject ofTheNew, JsonObject ofTheFirst) = ExpectedOf(
                entry: entry,
                library: before.Body,
                values: kept ?? sent);
        Guid first = entry.IdsOf(filled)[0];

        LibraryAnswer added = await AddAsync(client: client, entry: entry, filled: filled, values: sent);
        LibraryAnswer edited = await EditAsync(client: client, entry: entry, id: first, version: 1, values: sent);
        IReadOnlyList<string> rows = await StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId);
        LibraryAnswer again = await EditAsync(client: client, entry: entry, id: first, version: 2, values: sent);
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);

        added.IsNoStore.ShouldBeTrue();
        ShouldHold(answer: added, version: 1, values: ofTheNew);
        added.Body["id"].ShouldNotBeNull().GetValue<Guid>().Version.ShouldBe(expected: 7);
        ShouldHold(answer: edited, version: 2, values: ofTheFirst);
        edited.Body["id"].ShouldNotBeNull().GetValue<Guid>().ShouldBe(expected: first);
        edited.Body["createdAt"].ShouldNotBeNull().GetValue<string>()
                .ShouldBe(expected: LibraryCalls.MomentOfTheFiller);
        again.Text.ShouldBe(expected: edited.Text);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId)).ShouldBe(expected: rows);
        JsonArray items = entry.ReadFrom(library: library.Body);
        items.Count.ShouldBe(expected: 3);
        items[0].ShouldNotBeNull().ToJsonString().ShouldBe(expected: edited.Body.ToJsonString());
        items[2].ShouldNotBeNull().ToJsonString().ShouldBe(expected: added.Body.ToJsonString());
    }

    /// <summary>
    /// Adds an item with values that break a rule, and edits one to them. Both answer 400 with every broken rule at
    /// its field, and nothing is stored.
    /// </summary>
    /// <param name="list">The name of the list.</param>
    /// <param name="values">The values of the item as JSON.</param>
    /// <param name="expected">The field errors in their order, each as its field, its code and its limit.</param>
    /// <returns>A task that completes when the proof has run.</returns>
    internal static Task ShouldNameTheFieldsAsync(string list, string values, string[] expected)
    {
        return ShouldRefuseAsync(
                list: list,
                values: values,
                proof: answer => answer.ShouldNameTheFields(expected: expected));
    }

    /// <summary>
    /// Adds an item with a value that the JSON contract cannot read, and edits one to it. Both answer 400 without a
    /// code, and nothing is stored.
    /// </summary>
    /// <param name="list">The name of the list.</param>
    /// <param name="values">The values of the item as JSON.</param>
    /// <returns>A task that completes when the proof has run.</returns>
    internal static Task ShouldNotBindAsync(string list, string values)
    {
        return ShouldRefuseAsync(
                list: list,
                values: values,
                proof: answer =>
                {
                    answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest, customMessage: answer.Text);
                    answer.Code.ShouldBeNull(customMessage: answer.Text);
                });
    }

    /// <summary>
    /// Gives the text that the add of an item to a list of the library itself sends, as <see cref="TextOf"/> writes it.
    /// </summary>
    /// <param name="values">The values of the item.</param>
    /// <returns>The body, with the id of any library.</returns>
    internal static string TextOfAnAdd(JsonObject values)
    {
        return TextOf(body: LibraryBodies.Add(libraryId: Guid.NewGuid(), values: values.DeepClone().AsObject()));
    }

    /// <summary>
    /// Gives the text of a body with each sign as itself and not as a code, which is how a browser writes it. So its
    /// size is the one of a request of the app.
    /// </summary>
    /// <param name="body">The body.</param>
    /// <returns>The text.</returns>
    internal static string TextOf(JsonObject body)
    {
        return body.ToJsonString(options: _unescaped);
    }

    private const string Email = "ada.lovelace@example.test";

    private static readonly JsonSerializerOptions _unescaped = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static async Task ShouldRefuseAsync(string list, string values, Action<LibraryAnswer> proof)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryLists.Entry entry = LibraryLists.Find(name: list);
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId);

        LibraryAnswer added = await AddAsync(client: client, entry: entry, filled: filled, values: values);
        LibraryAnswer edited = await EditAsync(
                client: client,
                entry: entry,
                id: entry.IdsOf(filled)[0],
                version: 1,
                values: values);

        proof(added);
        proof(edited);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId)).ShouldBe(expected: before);
    }

    private static Task<LibraryFiller.Filled> SignInAsync(ResumeApiFactory factory, HttpClient client)
    {
        return LibraryFiller.SignInWithALibraryAsync(factory: factory, client: client, email: Email);
    }

    private static Task<LibraryAnswer> AddAsync(
            HttpClient client,
            LibraryLists.Entry entry,
            LibraryFiller.Filled filled,
            string values)
    {
        JsonObject item = ObjectOf(json: values);
        return LibraryCalls.SendTextAsync(
                client: client,
                method: HttpMethod.Post,
                address: entry.AddressOf(filled),
                json: TextOf(body: entry.IsUnderAnItem
                        ? item
                        : LibraryBodies.Add(libraryId: filled.LibraryId, values: item)));
    }

    private static Task<LibraryAnswer> EditAsync(
            HttpClient client,
            LibraryLists.Entry entry,
            Guid id,
            int version,
            string values)
    {
        return LibraryCalls.SendTextAsync(
                client: client,
                method: HttpMethod.Put,
                address: LibraryCalls.AddressOf(list: entry.AddressOfItems, id: id),
                json: TextOf(body: LibraryBodies.Edit(version: version, values: ObjectOf(json: values))));
    }

    /// <summary>
    /// Gives the values that a new item and the first item of a list are answered with. Where an item holds a list of
    /// its own, the first one keeps what the library showed in it, and a new one starts with nothing in it.
    /// </summary>
    private static (JsonObject OfTheNew, JsonObject OfTheFirst) ExpectedOf(
            LibraryLists.Entry entry,
            JsonObject library,
            string values)
    {
        JsonObject ofTheNew = ObjectOf(json: values);
        JsonObject ofTheFirst = ObjectOf(json: values);
        if (LibraryLists.NameOfTheListIn(list: entry) is string inner)
        {
            JsonArray stored = entry.ReadFrom(library: library)[0].ShouldNotBeNull()[inner].ShouldNotBeNull().AsArray();
            stored.Count.ShouldBe(expected: 2);
            ofTheNew[inner] = new JsonArray();
            ofTheFirst[inner] = stored.DeepClone();
        }

        return (ofTheNew, ofTheFirst);
    }

    /// <summary>
    /// Expects an item with exactly the given values. Its id and its moment are taken from the answer itself.
    /// </summary>
    private static void ShouldHold(LibraryAnswer answer, int version, JsonObject values)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: answer.Text);
        JsonObject expected = values.DeepClone().AsObject();
        expected["id"] = answer.Body["id"].ShouldNotBeNull().DeepClone();
        expected["createdAt"] = answer.Body["createdAt"].ShouldNotBeNull().DeepClone();
        expected["version"] = version;
        Sorted(body: answer.Body).ShouldBe(expected: Sorted(body: expected));
    }

    private static string[] Sorted(JsonObject body)
    {
        return
        [
            .. body.Select(selector: member => $"{member.Key}: {member.Value?.ToJsonString(options: _unescaped)}")
                    .Order(comparer: StringComparer.Ordinal),
        ];
    }

    private static JsonObject ObjectOf(string json)
    {
        return JsonNode.Parse(json: json).ShouldNotBeNull().AsObject();
    }
}
