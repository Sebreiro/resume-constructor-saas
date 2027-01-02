using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.Domain.Library;
using Shouldly;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The calls of the routes of the resumes that several test classes make, as the app makes them, with the resume and
/// the library such a test starts from and the rows an answer has to hold.
/// </summary>
internal static class ResumeCalls
{
    /// <summary>The names of the fixed sections, in the order of a resume that says nothing about it.</summary>
    internal static readonly string[] FixedSections =
    [
        "Summaries",
        "WorkExperience",
        "Education",
        "Skills",
        "Languages",
        "Projects",
        "Certifications",
    ];

    /// <summary>Makes the body of a new resume.</summary>
    /// <param name="libraryId">The id of the library.</param>
    /// <param name="name">The name; nothing is left out.</param>
    /// <returns>The body.</returns>
    internal static JsonObject CreateBody(Guid libraryId, string? name)
    {
        var body = new JsonObject { ["libraryId"] = libraryId };
        if (name is not null)
        {
            body["name"] = name;
        }

        return body;
    }

    /// <summary>Makes the body of a rename.</summary>
    /// <param name="version">The version the user saw.</param>
    /// <param name="name">The name.</param>
    /// <returns>The body.</returns>
    internal static JsonObject RenameBody(int version, string name)
    {
        return new JsonObject { ["version"] = version, ["name"] = name };
    }

    /// <summary>Makes the body that ticks items or leaves them out.</summary>
    /// <param name="isShown">Whether the items are in.</param>
    /// <param name="itemIds">The ids of the items.</param>
    /// <returns>The body.</returns>
    internal static JsonObject ShowBody(bool isShown, params Guid[] itemIds)
    {
        JsonObject body = OrderBody(itemIds: itemIds);
        body["isShown"] = isShown;
        return body;
    }

    /// <summary>Makes the body of an order of items.</summary>
    /// <param name="itemIds">The ids of every item of one list, in the new order.</param>
    /// <returns>The body.</returns>
    internal static JsonObject OrderBody(params Guid[] itemIds)
    {
        return new JsonObject
        {
            ["itemIds"] = new JsonArray(items: [.. itemIds.Select(selector: id => JsonValue.Create(value: id))]),
        };
    }

    /// <summary>Makes the body of an order of the sections.</summary>
    /// <param name="places">The places, such as those of <see cref="FixedPlace"/> and <see cref="OwnPlace"/>.</param>
    /// <returns>The body.</returns>
    internal static JsonObject OrderSectionsBody(params JsonObject[] places)
    {
        return new JsonObject { ["sections"] = new JsonArray(items: [.. places]) };
    }

    /// <summary>Makes the place of a fixed section.</summary>
    /// <param name="section">Its name.</param>
    /// <returns>The place.</returns>
    internal static JsonObject FixedPlace(string section)
    {
        return new JsonObject { ["section"] = section };
    }

    /// <summary>Makes the place of a custom section.</summary>
    /// <param name="itemId">Its id.</param>
    /// <returns>The place.</returns>
    internal static JsonObject OwnPlace(Guid itemId)
    {
        return new JsonObject { ["itemId"] = itemId };
    }

    /// <summary>Gives the address of one resume.</summary>
    /// <param name="resumeId">The id of the resume.</param>
    /// <returns>The address.</returns>
    internal static string AddressOf(Guid resumeId)
    {
        return LibraryCalls.AddressOf(list: ApiRoutes.Resumes, id: resumeId);
    }

    /// <summary>Makes a resume.</summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="libraryId">The id of the library.</param>
    /// <param name="name">The name; nothing is left out of the body.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static Task<LibraryAnswer> CreateAsync(HttpClient client, Guid libraryId, string? name)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Post,
                address: ApiRoutes.Resumes,
                body: CreateBody(libraryId: libraryId, name: name));
    }

    /// <summary>Reads the list of the resumes of the session of a client.</summary>
    /// <param name="client">A client of the host.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static Task<LibraryAnswer> ListAsync(HttpClient client)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Get,
                address: ApiRoutes.Resumes,
                content: null);
    }

    /// <summary>Reads one resume.</summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="resumeId">The id of the resume.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static Task<LibraryAnswer> GetAsync(HttpClient client, Guid resumeId)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Get,
                address: AddressOf(resumeId: resumeId),
                content: null);
    }

    /// <summary>Gives a resume another name.</summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="resumeId">The id of the resume.</param>
    /// <param name="version">The version the user saw.</param>
    /// <param name="name">The name.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static Task<LibraryAnswer> RenameAsync(HttpClient client, Guid resumeId, int version, string name)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Put,
                address: AddressOf(resumeId: resumeId),
                body: RenameBody(version: version, name: name));
    }

    /// <summary>Ticks items of a resume or leaves them out.</summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="resumeId">The id of the resume.</param>
    /// <param name="isShown">Whether the items are in.</param>
    /// <param name="itemIds">The ids of the items.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static Task<LibraryAnswer> ShowAsync(
            HttpClient client,
            Guid resumeId,
            bool isShown,
            params Guid[] itemIds)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Put,
                address: $"{AddressOf(resumeId: resumeId)}/items/shown",
                body: ShowBody(isShown: isShown, itemIds: itemIds));
    }

    /// <summary>Puts the items of one list of a resume in an order.</summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="resumeId">The id of the resume.</param>
    /// <param name="itemIds">The ids of every item of the list, in the new order.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static Task<LibraryAnswer> OrderItemsAsync(HttpClient client, Guid resumeId, params Guid[] itemIds)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Put,
                address: $"{AddressOf(resumeId: resumeId)}/items/order",
                body: OrderBody(itemIds: itemIds));
    }

    /// <summary>Puts the sections of a resume in an order.</summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="resumeId">The id of the resume.</param>
    /// <param name="body">The body, such as the one of <see cref="OrderSectionsBody"/>.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static Task<LibraryAnswer> OrderSectionsAsync(HttpClient client, Guid resumeId, JsonObject body)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Put,
                address: $"{AddressOf(resumeId: resumeId)}/sections/order",
                body: body);
    }

    /// <summary>Deletes a resume.</summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="resumeId">The id of the resume.</param>
    /// <param name="version">The version the user saw.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static Task<LibraryAnswer> DeleteAsync(HttpClient client, Guid resumeId, int version)
    {
        return LibraryCalls.DeleteAsync(client: client, list: ApiRoutes.Resumes, id: resumeId, version: version);
    }

    /// <summary>Makes a resume and expects that it is made.</summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="libraryId">The id of the library.</param>
    /// <returns>A task whose result is the id of the resume, which has the revision 1 and no row.</returns>
    internal static async Task<Guid> AddAsync(HttpClient client, Guid libraryId)
    {
        LibraryAnswer created = await CreateAsync(client: client, libraryId: libraryId, name: ResumeFiller.Name);
        created.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: created.Text);
        return created.Body["id"].ShouldNotBeNull().GetValue<Guid>();
    }

    /// <summary>
    /// Makes an account with a full library and a resume without a row, and signs the client in to it.
    /// </summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="client">A client of the same host, which keeps cookies.</param>
    /// <param name="email">The e-mail address of the new account.</param>
    /// <returns>A task whose result is the ids of the library and the id of the resume.</returns>
    internal static async Task<(LibraryFiller.Filled Library, Guid ResumeId)> SignInWithAnEmptyResumeAsync(
            WebApplicationFactory<Program> factory,
            HttpClient client,
            string email)
    {
        LibraryFiller.Filled library = await LibraryFiller.SignInWithALibraryAsync(
                factory: factory,
                client: client,
                email: email);
        return (library, await AddAsync(client: client, libraryId: library.LibraryId));
    }

    /// <summary>
    /// Adds many items to the library of an account by one change through the library port, for a test of a bound.
    /// </summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="accountId">The id of a stored account.</param>
    /// <param name="count">How many items there will be.</param>
    /// <param name="add">Adds one item, which gets the seed and its number from zero.</param>
    /// <returns>A task whose result is the ids of the items, in the order in which they were added.</returns>
    internal static async Task<Guid[]> AddItemsAsync(
            WebApplicationFactory<Program> factory,
            Guid accountId,
            int count,
            Func<UserLibrary, ItemSeed, int, LibraryChangeResult> add)
    {
        ItemSeed[] seeds = LibraryFiller.NewSeeds(count: count);
        LibraryChangeResult result = await LibraryFiller.ChangeAsync(
                factory: factory,
                accountId: accountId,
                action: ChangeAction.CustomSectionAdded,
                change: library => seeds.Select(selector: (seed, index) => add(library, seed, index)).ToArray()[^1]);
        result.Outcome.ShouldBe(expected: LibraryChangeOutcome.Done);
        result.Library.AddedItems.Count.ShouldBe(expected: count);
        return [.. seeds.Select(selector: seed => seed.Id)];
    }

    /// <summary>Gives a row about an item as an answer holds it. What the row does not say is left out of it.</summary>
    /// <param name="itemId">The id of the item.</param>
    /// <param name="isShown">Whether the item is in; nothing for a row without a word on it.</param>
    /// <param name="position">The place; nothing for a row without one.</param>
    /// <returns>The row as JSON.</returns>
    internal static string Row(Guid itemId, bool? isShown = null, int? position = null)
    {
        var row = new JsonObject { ["itemId"] = itemId };
        if (isShown is not null)
        {
            row["isShown"] = isShown;
        }

        if (position is not null)
        {
            row["position"] = position;
        }

        return row.ToJsonString();
    }

    /// <summary>Expects a stored resume with exactly the given rows about items, in any order.</summary>
    /// <param name="answer">The answer.</param>
    /// <param name="revision">The revision.</param>
    /// <param name="items">The rows, such as those of <see cref="Row"/>.</param>
    internal static void ShouldHoldRows(LibraryAnswer answer, int revision, params string[] items)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: answer.Text);
        answer.Body["revision"].ShouldNotBeNull().GetValue<int>().ShouldBe(expected: revision);
        answer.Body["items"].ShouldNotBeNull().AsArray()
                .Select(selector: row => row.ShouldNotBeNull().ToJsonString())
                .ShouldBe(expected: items, ignoreOrder: true);
    }
}
