using System;
using System.Linq;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using ResumeConstructor.Core.API.Abstractions;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>The calls of the routes of the resumes that several test classes make, as the app makes them.</summary>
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
}
