using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Net.Mime;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL.Persistence;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>The calls of the library routes that several test classes make, as the app makes them.</summary>
internal static class LibraryCalls
{
    /// <summary>
    /// The address under which one role is edited and deleted. It is no list: a role stands under a job.
    /// </summary>
    internal const string Roles = ApiRoutes.Library + "/roles";

    /// <summary>
    /// The address under which one bullet is edited and deleted. It is no list: a bullet stands under a role.
    /// </summary>
    internal const string Bullets = ApiRoutes.Library + "/bullets";

    /// <summary>
    /// The address under which one skill is edited and deleted. It is no list: a skill stands under a skill group.
    /// </summary>
    internal const string Skills = ApiRoutes.Library + "/skills";

    /// <summary>
    /// The address under which one custom item is edited and deleted. It is no list: a custom item stands under a
    /// custom section.
    /// </summary>
    internal const string CustomItems = ApiRoutes.Library + "/custom-items";

    /// <summary>The moment every item of <see cref="LibraryFiller"/> was made, as an answer names it.</summary>
    internal const string MomentOfTheFiller = "2027-01-02T03:04:05+00:00";

    /// <summary>Makes an account with a verified address and signs the client in to it.</summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="client">A client of the same host, which keeps cookies.</param>
    /// <param name="email">The e-mail address of the new account.</param>
    /// <returns>A task whose result is the id of the account, which is the id of its library.</returns>
    internal static async Task<Guid> SignInNewAsync(
            WebApplicationFactory<Program> factory,
            HttpClient client,
            string email)
    {
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: email);
        await TestAccounts.SignInAsync(client: client, email: email);
        return accountId;
    }

    /// <summary>Removes an account behind the back of its sessions, with everything it owns.</summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="accountId">The id of the account.</param>
    /// <returns>A task that completes when the account is gone.</returns>
    internal static async Task RemoveAccountAsync(WebApplicationFactory<Program> factory, Guid accountId)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        int removed = await context.Set<StoredAccount>()
                .Where(predicate: account => account.Id == accountId)
                .ExecuteDeleteAsync(cancellationToken: TestContext.Current.CancellationToken);
        removed.ShouldBe(expected: 1);
    }

    /// <summary>Makes the body of a save of a profile. A value that is nothing is left out.</summary>
    /// <param name="libraryId">The id of the library.</param>
    /// <param name="fullName">The full name.</param>
    /// <param name="location">The location.</param>
    /// <param name="version">The version the user saw.</param>
    /// <returns>The body.</returns>
    internal static JsonObject ProfileBody(
            Guid libraryId,
            string? fullName = "Ada Example",
            string? location = null,
            int? version = null)
    {
        var body = new JsonObject { ["libraryId"] = libraryId };
        AddUnlessNull(body: body, name: "fullName", value: fullName);
        AddUnlessNull(body: body, name: "location", value: location);
        AddUnlessNull(body: body, name: "version", value: version);
        return body;
    }

    /// <summary>Makes the body of a new contact. A value that is nothing is left out.</summary>
    /// <param name="libraryId">The id of the library.</param>
    /// <param name="type">The type by its name in the contract.</param>
    /// <param name="value">The address or the number.</param>
    /// <param name="label">The label.</param>
    /// <returns>The body.</returns>
    internal static JsonObject AddContactBody(Guid libraryId, string type, string? value, string? label = null)
    {
        var body = new JsonObject { ["libraryId"] = libraryId, ["type"] = type };
        AddUnlessNull(body: body, name: "value", value: value);
        AddUnlessNull(body: body, name: "label", value: label);
        return body;
    }

    /// <summary>Makes the body of an edit of a contact. A value that is nothing is left out.</summary>
    /// <param name="version">The version the user saw.</param>
    /// <param name="type">The type by its name in the contract.</param>
    /// <param name="value">The address or the number.</param>
    /// <param name="label">The label.</param>
    /// <returns>The body.</returns>
    internal static JsonObject EditContactBody(int version, string type, string? value, string? label = null)
    {
        var body = new JsonObject { ["version"] = version, ["type"] = type };
        AddUnlessNull(body: body, name: "value", value: value);
        AddUnlessNull(body: body, name: "label", value: label);
        return body;
    }

    /// <summary>Makes the body of a new job. A value that is nothing is left out.</summary>
    /// <param name="libraryId">The id of the library.</param>
    /// <param name="company">The name of the company.</param>
    /// <param name="role">The first role, such as the one of <see cref="RoleBody"/>.</param>
    /// <param name="description">The description.</param>
    /// <returns>The body.</returns>
    internal static JsonObject AddJobBody(Guid libraryId, string? company, JsonNode? role, string? description = null)
    {
        var body = new JsonObject { ["libraryId"] = libraryId };
        AddUnlessNull(body: body, name: "company", value: company);
        AddUnlessNull(body: body, name: "description", value: description);
        AddUnlessNull(body: body, name: "role", value: role);
        return body;
    }

    /// <summary>Makes the values of a role. A value that is nothing is left out.</summary>
    /// <param name="title">The title.</param>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    /// <param name="location">The place of work.</param>
    /// <returns>The values as a JSON object.</returns>
    internal static JsonObject RoleBody(
            string? title,
            string? start,
            string? end = null,
            string? location = null)
    {
        JsonObject body = [];
        AddUnlessNull(body: body, name: "title", value: title);
        AddUnlessNull(body: body, name: "start", value: start);
        AddUnlessNull(body: body, name: "end", value: end);
        AddUnlessNull(body: body, name: "location", value: location);
        return body;
    }

    /// <summary>Makes the body of an edit of a role.</summary>
    /// <param name="version">The version the user saw.</param>
    /// <param name="role">The values, such as those of <see cref="RoleBody"/>. The version is added to them.</param>
    /// <returns>The body.</returns>
    internal static JsonObject EditRoleBody(int version, JsonObject role)
    {
        role["version"] = version;
        return role;
    }

    /// <summary>Makes the body of an edit of a job. A value that is nothing is left out.</summary>
    /// <param name="version">The version the user saw.</param>
    /// <param name="company">The name of the company.</param>
    /// <param name="description">The description.</param>
    /// <returns>The body.</returns>
    internal static JsonObject EditJobBody(int version, string? company, string? description = null)
    {
        var body = new JsonObject { ["version"] = version };
        AddUnlessNull(body: body, name: "company", value: company);
        AddUnlessNull(body: body, name: "description", value: description);
        return body;
    }

    /// <summary>Makes a run of a text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="bold">Whether the text is bold.</param>
    /// <param name="link">The address the text links to. Nothing is left out.</param>
    /// <returns>The run as a JSON object.</returns>
    internal static JsonObject Run(string text, bool bold = false, string? link = null)
    {
        var run = new JsonObject { ["text"] = text, ["bold"] = bold };
        AddUnlessNull(body: run, name: "link", value: link);
        return run;
    }

    /// <summary>Makes the body of a new bullet.</summary>
    /// <param name="runs">The runs of its text, such as those of <see cref="Run"/>.</param>
    /// <returns>The body.</returns>
    internal static JsonObject AddBulletBody(params JsonObject[] runs)
    {
        return new JsonObject { ["runs"] = new JsonArray(items: [.. runs]) };
    }

    /// <summary>Makes the body of an edit of a bullet.</summary>
    /// <param name="version">The version the user saw.</param>
    /// <param name="runs">The runs of its text, such as those of <see cref="Run"/>.</param>
    /// <returns>The body.</returns>
    internal static JsonObject EditBulletBody(int version, params JsonObject[] runs)
    {
        JsonObject body = AddBulletBody(runs: runs);
        body["version"] = version;
        return body;
    }

    /// <summary>Makes the body of an order.</summary>
    /// <param name="ids">The ids of the list in the new order.</param>
    /// <returns>The body.</returns>
    internal static JsonObject OrderBody(IReadOnlyList<Guid> ids)
    {
        return new JsonObject
        {
            ["ids"] = new JsonArray(items: [.. ids.Select(selector: id => JsonValue.Create(value: id))]),
        };
    }

    /// <summary>Gives the address of the roles of a job.</summary>
    /// <param name="jobId">The id of the job.</param>
    /// <returns>The address.</returns>
    internal static string RolesOf(Guid jobId)
    {
        return $"{AddressOf(list: ApiRoutes.LibraryJobs, id: jobId)}/roles";
    }

    /// <summary>Gives the address of the bullets of a role.</summary>
    /// <param name="roleId">The id of the role.</param>
    /// <returns>The address.</returns>
    internal static string BulletsOf(Guid roleId)
    {
        return $"{AddressOf(list: Roles, id: roleId)}/bullets";
    }

    /// <summary>Gives the address of the skills of a skill group.</summary>
    /// <param name="skillGroupId">The id of the skill group.</param>
    /// <returns>The address.</returns>
    internal static string SkillsOf(Guid skillGroupId)
    {
        return $"{AddressOf(list: ApiRoutes.LibrarySkillGroups, id: skillGroupId)}/skills";
    }

    /// <summary>Gives the address of the items of a custom section.</summary>
    /// <param name="customSectionId">The id of the custom section.</param>
    /// <returns>The address.</returns>
    internal static string CustomItemsOf(Guid customSectionId)
    {
        return $"{AddressOf(list: ApiRoutes.LibraryCustomSections, id: customSectionId)}/items";
    }

    /// <summary>Gives the address of one item.</summary>
    /// <param name="list">The address of the list, such as <see cref="ApiRoutes.LibraryContacts"/>.</param>
    /// <param name="id">The id of the item.</param>
    /// <returns>The address.</returns>
    internal static string AddressOf(string list, Guid id)
    {
        return $"{list}/{id}";
    }

    /// <summary>Deletes an item.</summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="list">The address of the list, such as <see cref="ApiRoutes.LibraryContacts"/>.</param>
    /// <param name="id">The id of the item.</param>
    /// <param name="version">The version the user saw.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static Task<LibraryAnswer> DeleteAsync(HttpClient client, string list, Guid id, int version)
    {
        return SendAsync(
                client: client,
                method: HttpMethod.Delete,
                address: string.Create(
                        provider: CultureInfo.InvariantCulture,
                        handler: $"{AddressOf(list: list, id: id)}?version={version}"));
    }

    /// <summary>Calls any route of the library.</summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="method">The method.</param>
    /// <param name="address">The address, with its query.</param>
    /// <param name="body">The body; nothing for a call without one.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static async Task<LibraryAnswer> SendAsync(
            HttpClient client,
            HttpMethod method,
            string address,
            JsonObject? body = null)
    {
        using JsonContent? content = body is null ? null : JsonContent.Create(inputValue: body);
        return await SendAsync(client: client, method: method, address: address, content: content);
    }

    /// <summary>
    /// Calls any route of the library with a body that is written by hand, for what no JSON writer would write.
    /// </summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="method">The method.</param>
    /// <param name="address">The address, with its query.</param>
    /// <param name="json">The body as it is sent.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static async Task<LibraryAnswer> SendTextAsync(
            HttpClient client,
            HttpMethod method,
            string address,
            string json)
    {
        using var content = new StringContent(
                content: json,
                encoding: Encoding.UTF8,
                mediaType: MediaTypeNames.Application.Json);
        return await SendAsync(client: client, method: method, address: address, content: content);
    }

    /// <summary>Calls any route of the library with any content.</summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="method">The method.</param>
    /// <param name="address">The address, with its query.</param>
    /// <param name="content">The content, which the caller disposes; nothing for a call without one.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static async Task<LibraryAnswer> SendAsync(
            HttpClient client,
            HttpMethod method,
            string address,
            HttpContent? content)
    {
        using var request = new HttpRequestMessage(method: method, requestUri: address) { Content = content };
        using HttpResponseMessage response = await client.SendAsync(
                request: request,
                cancellationToken: TestContext.Current.CancellationToken);
        return await LibraryAnswer.ReadAsync(response: response);
    }

    /// <summary>Saves a profile.</summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="body">The body, such as the one of <see cref="ProfileBody"/>.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static async Task<LibraryAnswer> PutProfileAsync(HttpClient client, JsonObject body)
    {
        using var content = JsonContent.Create(inputValue: body);
        return await PutProfileAsync(client: client, content: content);
    }

    /// <summary>Sends any content to the route that saves a profile.</summary>
    /// <param name="client">A client of the host.</param>
    /// <param name="content">The content, which the caller disposes.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static async Task<LibraryAnswer> PutProfileAsync(HttpClient client, HttpContent content)
    {
        using HttpResponseMessage response = await client.PutAsync(
                requestUri: ApiRoutes.LibraryProfile,
                content: content,
                cancellationToken: TestContext.Current.CancellationToken);
        return await LibraryAnswer.ReadAsync(response: response);
    }

    /// <summary>Reads the library of the session of a client.</summary>
    /// <param name="client">A client of the host.</param>
    /// <returns>A task whose result is the answer.</returns>
    internal static async Task<LibraryAnswer> GetLibraryAsync(HttpClient client)
    {
        using HttpResponseMessage response = await client.GetAsync(
                requestUri: ApiRoutes.Library,
                cancellationToken: TestContext.Current.CancellationToken);
        return await LibraryAnswer.ReadAsync(response: response);
    }

    private static void AddUnlessNull(JsonObject body, string name, JsonNode? value)
    {
        if (value is not null)
        {
            body.Add(propertyName: name, value: value);
        }
    }
}
