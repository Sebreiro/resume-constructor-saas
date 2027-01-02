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
/// Proofs of the routes that add, edit and delete a job: a job is made together with its first role, an edit leaves the
/// roles alone, and a deletion takes everything under the job. The order of the jobs is proved by
/// <see cref="LibraryOrderTests"/>, and that another user gets nothing by a walk over every route.
/// </summary>
public sealed class JobTests
{
    /// <summary>Gets jobs whose values break a rule, each as the members of the body, with the field errors.</summary>
    public static TheoryData<string?, string?, string?, string?, string?, string[]> WrongValues
    {
        get
        {
            return new()
            {
                { "First Ltd", null, "2020", null, null, ["role.title Required"] },
                { "First Ltd", "Engineer", null, null, null, ["role.start Required"] },
                { "First Ltd", "Engineer", "2020-13", null, null, ["role.start Invalid"] },
                { "First Ltd", "Engineer", "1899", null, null, ["role.start Invalid"] },
                { "First Ltd", "Engineer", "2020", "March 2021", null, ["role.end Invalid"] },
                { "First Ltd", _longText, "2020", null, _longText, _twoTooLong },
                { null, " ", " ", null, null, ["company Required", "role.title Required", "role.start Required"] },
            };
        }
    }

    /// <summary>
    /// A new job answers 200 with the job and its first role, each with an id of its own and the version 1, and stands
    /// at the end of the jobs that the library then shows. Both are one change set.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostJob_WithItsFirstRole_AnswersBothWithTheirIds()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer added = await PostAsync(
                client: client,
                body: LibraryCalls.AddJobBody(
                        libraryId: filled.LibraryId,
                        company: "Third Ltd",
                        role: LibraryCalls.RoleBody(
                                title: "Engineer",
                                start: "2020-05",
                                end: "2021",
                                location: "Example City"),
                        description: "Makes more examples"));
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);

        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        added.IsNoStore.ShouldBeTrue();
        Guid jobId = added.Body["id"].ShouldNotBeNull().GetValue<Guid>();
        Guid roleId = FirstRoleOf(job: added.Body)["id"].ShouldNotBeNull().GetValue<Guid>();
        roleId.ShouldNotBe(expected: jobId);
        added.ShouldHoldJson(expected: $$"""
                {
                  "id": "{{jobId}}",
                  "version": 1,
                  "createdAt": "{{added.Body["createdAt"]}}",
                  "company": "Third Ltd",
                  "description": "Makes more examples",
                  "roles": [
                    {
                      "id": "{{roleId}}",
                      "version": 1,
                      "createdAt": "{{FirstRoleOf(job: added.Body)["createdAt"]}}",
                      "title": "Engineer",
                      "start": "2020-05",
                      "end": "2021",
                      "location": "Example City",
                      "bullets": []
                    }
                  ]
                }
                """);
        JsonObject[] jobs = JobsOf(library: library);
        IdsOf(items: jobs).ShouldBe(expected: [.. filled.JobIds, jobId]);
        jobs[2].ToJsonString().ShouldBe(expected: added.Body.ToJsonString());
        await ShouldHaveGrownAsync(factory: factory, filled: filled, before: before, items: 2, entries: 2);
    }

    /// <summary>
    /// Values that break a rule answer 400 with every broken rule. A field of the first role is named by its path, such
    /// as <c>role.title</c>. Neither the job nor the role is stored.
    /// </summary>
    /// <param name="company">The company, or nothing for a body without one.</param>
    /// <param name="title">The title of the role, or nothing for a role without one.</param>
    /// <param name="start">The start of the role, or nothing for a role without one.</param>
    /// <param name="end">The end of the role, or nothing for a role without one.</param>
    /// <param name="location">The place of work, or nothing for a role without one.</param>
    /// <param name="expected">The field errors.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(WrongValues))]
    public async Task PostJob_WrongRole_NamesItsFieldsWithTheirPath(
            string? company,
            string? title,
            string? start,
            string? end,
            string? location,
            string[] expected)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        LibraryAnswer answer = await PostAsync(
                client: client,
                body: LibraryCalls.AddJobBody(
                        libraryId: libraryId,
                        company: company,
                        role: LibraryCalls.RoleBody(title: title, start: start, end: end, location: location)));

        answer.ShouldNameTheFields(expected: expected);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId)).ShouldBeEmpty();
    }

    /// <summary>
    /// A job without a role is no body of the route: a role that is left out, one that is nothing and one that is a
    /// list answer 400 without a code, and no job is stored.
    /// </summary>
    /// <param name="role">The role as JSON, or nothing for a body without one.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(null)]
    [InlineData("null")]
    [InlineData("[]")]
    public async Task PostJob_WithoutARole_Answers400(string? role)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        JsonObject body = LibraryCalls.AddJobBody(libraryId: libraryId, company: "First Ltd", role: null);
        if (role is not null)
        {
            body["role"] = JsonNode.Parse(json: role);
        }

        LibraryAnswer answer = await PostAsync(client: client, body: body);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        answer.Code.ShouldBeNull();
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId)).ShouldBeEmpty();
    }

    /// <summary>
    /// The dates of a role come back as they were sent: a year alone, a month, no end, and dates in the future. An end
    /// in the year of its start is no end before it when one of the two has no month.
    /// </summary>
    /// <param name="start">The start.</param>
    /// <param name="end">The end, or nothing for a role the person still holds.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("2019", null)]
    [InlineData("2020-05", null)]
    [InlineData("2020", "2021-03")]
    [InlineData("2020-05", "2020-05")]
    [InlineData("2020-05", "2020")]
    [InlineData("2099-01", "2100-12")]
    public async Task PostJob_DatesOfARole_ComeBackAsSent(string start, string? end)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        LibraryAnswer added = await PostAsync(
                client: client,
                body: LibraryCalls.AddJobBody(
                        libraryId: libraryId,
                        company: "First Ltd",
                        role: LibraryCalls.RoleBody(title: "Engineer", start: start, end: end)));
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);

        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        foreach (JsonObject role in (JsonObject[])
                [FirstRoleOf(job: added.Body), FirstRoleOf(job: JobsOf(library: library)[0])])
        {
            role["start"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: start);
            (role["end"]?.GetValue<string>()).ShouldBe(expected: end);
            role.ContainsKey(propertyName: "end").ShouldBe(expected: end is not null);
        }
    }

    /// <summary>
    /// An end before its start answers 400 with a field error on <c>role.end</c>, by the year and by the month.
    /// </summary>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("2021", "2020")]
    [InlineData("2021-03", "2021-02")]
    [InlineData("2021", "2020-12")]
    public async Task PostJob_EndBeforeStart_NamesTheEnd(string start, string end)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        LibraryAnswer answer = await PostAsync(
                client: client,
                body: LibraryCalls.AddJobBody(
                        libraryId: libraryId,
                        company: "First Ltd",
                        role: LibraryCalls.RoleBody(title: "Engineer", start: start, end: end)));

        answer.ShouldNameTheFields(expected: ["role.end Invalid"]);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId)).ShouldBeEmpty();
    }

    /// <summary>
    /// A form that was opened for another account answers 404 with the code <c>NotFound</c> and stores nothing for
    /// either account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostJob_LibraryOfAnotherAccount_Answers404()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpClient other = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        Guid otherId = await LibraryCalls.SignInNewAsync(factory: factory, client: other, email: OtherEmail);

        LibraryAnswer answer = await PostAsync(
                client: client,
                body: LibraryCalls.AddJobBody(
                        libraryId: otherId,
                        company: "First Ltd",
                        role: LibraryCalls.RoleBody(title: "Engineer", start: "2020")));

        answer.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId)).ShouldBeEmpty();
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: otherId)).ShouldBeEmpty();
    }

    /// <summary>
    /// An edit with the version the user saw answers the next version. The job keeps its id, its place and its roles,
    /// which keep their versions and their bullets.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutJob_SeenVersion_KeepsTheRolesAndTheId()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        JsonObject before = JobsOf(library: await LibraryCalls.GetLibraryAsync(client: client))[0];

        LibraryAnswer edited = await PutAsync(
                client: client,
                id: filled.JobIds[0],
                body: LibraryCalls.EditJobBody(version: 1, company: "Changed Ltd", description: "Changed"));
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);

        edited.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: edited.Text);
        edited.IsNoStore.ShouldBeTrue();
        before["version"] = 2;
        before["company"] = "Changed Ltd";
        before["description"] = "Changed";
        before["roles"].ShouldNotBeNull().AsArray().Count.ShouldBe(expected: 2);
        edited.ShouldHoldJson(expected: before.ToJsonString());
        JsonObject[] jobs = JobsOf(library: library);
        IdsOf(items: jobs).ShouldBe(expected: filled.JobIds);
        jobs[0].ToJsonString().ShouldBe(expected: edited.Body.ToJsonString());
    }

    /// <summary>
    /// An edit with another version than the stored one answers 409 with the code <c>ItemChanged</c> and changes
    /// nothing.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutJob_OlderVersion_Answers409()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        Guid id = filled.JobIds[0];
        await PutAsync(client: client, id: id, body: LibraryCalls.EditJobBody(version: 1, company: "Tab One Ltd"));
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer answer = await PutAsync(
                client: client,
                id: id,
                body: LibraryCalls.EditJobBody(version: 1, company: "Tab Two Ltd"));

        answer.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ItemChanged");
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// A description of 300 signs is stored, and one of 301 answers 400 with the limit and changes nothing. A company
    /// that is left out is named beside it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutJob_DescriptionOf301Signs_Answers400()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        Guid id = filled.JobIds[0];
        LibraryAnswer longest = await PutAsync(
                client: client,
                id: id,
                body: LibraryCalls.EditJobBody(
                        version: 1,
                        company: "First Ltd",
                        description: new string(c: 'a', count: 300)));
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer answer = await PutAsync(
                client: client,
                id: id,
                body: LibraryCalls.EditJobBody(
                        version: 2,
                        company: null,
                        description: new string(c: 'a', count: 301)));

        longest.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: longest.Text);
        answer.ShouldNameTheFields(expected: ["company Required", "description TooLong 300"]);
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>An edit sends every value, so a description that is left out is removed.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutJob_NoDescription_RemovesIt()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);

        LibraryAnswer edited = await PutAsync(
                client: client,
                id: filled.JobIds[0],
                body: LibraryCalls.EditJobBody(version: 1, company: "First Ltd"));
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);

        edited.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: edited.Text);
        edited.Body["version"].ShouldNotBeNull().GetValue<int>().ShouldBe(expected: 2);
        edited.Body.ContainsKey(propertyName: "description").ShouldBeFalse();
        JobsOf(library: library)[0].ContainsKey(propertyName: "description").ShouldBeFalse();
    }

    /// <summary>
    /// An edit with the values the job already has answers 200 with the same version, and stores and records nothing.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutJob_TheSameValues_KeepsTheVersion()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer answer = await PutAsync(
                client: client,
                id: filled.JobIds[0],
                body: LibraryCalls.EditJobBody(version: 1, company: "First Ltd", description: "Makes examples"));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: answer.Text);
        answer.Body["version"].ShouldNotBeNull().GetValue<int>().ShouldBe(expected: 1);
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// A deletion answers 204 and takes the job with its two roles and their two bullets out of the library, as one
    /// change set with an entry for each of the five. The other job stays.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DeleteJob_WithRolesAndBullets_TakesAllOutOfTheLibrary()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer answer = await DeleteAsync(client: client, id: filled.JobIds[0], version: 1);
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: answer.Text);
        answer.Text.ShouldBeEmpty();
        IdsOf(items: JobsOf(library: library)).ShouldBe(expected: [filled.JobIds[1]]);
        await ShouldHaveGrownAsync(factory: factory, filled: filled, before: before, items: 0, entries: 5);
        IReadOnlyList<string> after = await ReadRowsAsync(factory: factory, filled: filled);
        string[] deleted = [.. after.Where(predicate: IsADeletedItem)];
        deleted.Length.ShouldBe(expected: 5);
        foreach (Guid id in (Guid[])[filled.JobIds[0], .. filled.RoleIds.Take(count: 2), .. filled.BulletIds])
        {
            deleted.ShouldContain(elementPredicate: row => row.Contains(
                    value: id.ToString(),
                    comparisonType: StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>
    /// A deletion with another version than the stored one answers 409 with the code <c>ItemChanged</c> and deletes
    /// nothing. The stored version then deletes it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DeleteJob_OlderVersion_Answers409()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        Guid id = filled.JobIds[0];
        await PutAsync(client: client, id: id, body: LibraryCalls.EditJobBody(version: 1, company: "Changed Ltd"));
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer answer = await DeleteAsync(client: client, id: id, version: 1);

        answer.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ItemChanged");
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
        LibraryAnswer deleted = await DeleteAsync(client: client, id: id, version: 2);
        deleted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: deleted.Text);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";

    private static readonly string _longText = new(c: 'a', count: 201);
    private static readonly string[] _twoTooLong = ["role.title TooLong 200", "role.location TooLong 200"];

    private static Task<LibraryFiller.Filled> SignInAsync(ResumeApiFactory factory, HttpClient client)
    {
        return LibraryFiller.SignInWithALibraryAsync(factory: factory, client: client, email: Email);
    }

    private static Task<IReadOnlyList<string>> ReadRowsAsync(ResumeApiFactory factory, LibraryFiller.Filled filled)
    {
        return StoredLibraryRows.ReadAsync(factory: factory, accountId: filled.LibraryId);
    }

    /// <summary>Expects one more change set, and as many more items and entries as named.</summary>
    private static async Task ShouldHaveGrownAsync(
            ResumeApiFactory factory,
            LibraryFiller.Filled filled,
            IReadOnlyList<string> before,
            int items,
            int entries)
    {
        IReadOnlyList<string> after = await ReadRowsAsync(factory: factory, filled: filled);
        foreach ((string table, int more) in ((string, int)[])
                [("library_item", items), ("change_set", 1), ("change_entry", entries)])
        {
            StoredLibraryRows.CountOf(rows: after, table: table).ShouldBe(
                    expected: StoredLibraryRows.CountOf(rows: before, table: table) + more,
                    customMessage: table);
        }
    }

    private static bool IsADeletedItem(string row)
    {
        return row.StartsWith(value: "library_item:", comparisonType: StringComparison.Ordinal)
                && !$"{row};".Contains(value: "deleted_at=;", comparisonType: StringComparison.Ordinal);
    }

    private static Task<LibraryAnswer> PostAsync(HttpClient client, JsonObject body)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Post,
                address: ApiRoutes.LibraryJobs,
                body: body);
    }

    private static Task<LibraryAnswer> PutAsync(HttpClient client, Guid id, JsonObject body)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Put,
                address: LibraryCalls.AddressOf(list: ApiRoutes.LibraryJobs, id: id),
                body: body);
    }

    private static Task<LibraryAnswer> DeleteAsync(HttpClient client, Guid id, int version)
    {
        return LibraryCalls.DeleteAsync(client: client, list: ApiRoutes.LibraryJobs, id: id, version: version);
    }

    private static JsonObject[] JobsOf(LibraryAnswer library)
    {
        return
        [
            .. library.Body["jobs"].ShouldNotBeNull().AsArray()
                    .Select(selector: job => job.ShouldNotBeNull().AsObject()),
        ];
    }

    private static JsonObject FirstRoleOf(JsonObject job)
    {
        return job["roles"].ShouldNotBeNull().AsArray().ShouldHaveSingleItem().ShouldNotBeNull().AsObject();
    }

    private static Guid[] IdsOf(JsonObject[] items)
    {
        return [.. items.Select(selector: item => item["id"].ShouldNotBeNull().GetValue<Guid>())];
    }
}
