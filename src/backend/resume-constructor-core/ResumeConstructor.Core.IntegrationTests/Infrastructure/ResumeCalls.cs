using System;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using ResumeConstructor.Core.API.Abstractions;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>The calls of the routes of the resumes that several test classes make, as the app makes them.</summary>
internal static class ResumeCalls
{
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
