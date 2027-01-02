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
/// Proofs of the routes that add, edit and delete a role: a role stands under a job of its own user, an edit leaves its
/// bullets alone, and the last role of a job stays. The order of the roles is proved by
/// <see cref="LibraryOrderTests"/>, and that another user gets nothing by a walk over every route.
/// </summary>
public sealed class RoleTests
{
    /// <summary>Gets roles whose values break a rule, each as the members of the body, with the field errors.</summary>
    public static TheoryData<string?, string?, string?, string?, string[]> WrongValues
    {
        get
        {
            return new()
            {
                { null, "2020", null, null, ["title Required"] },
                { "Engineer", null, null, null, ["start Required"] },
                { " ", " ", null, null, ["title Required", "start Required"] },
                { "Engineer", "2020-13", null, null, ["start Invalid"] },
                { "Engineer", "2020-00", null, null, ["start Invalid"] },
                { "Engineer", "2020-5", null, null, ["start Invalid"] },
                { "Engineer", "1899", null, null, ["start Invalid"] },
                { "Engineer", "2101", null, null, ["start Invalid"] },
                { "Engineer", "2020-05-01", null, null, ["start Invalid"] },
                { "Engineer", "2020", "March 2021", null, ["end Invalid"] },
                { "Engineer", "2021", "2020", null, ["end Invalid"] },
                { "Engineer", "2021-03", "2021-02", null, ["end Invalid"] },
                { "Engineer", "2021", "2020-12", null, ["end Invalid"] },
                { "Keeper\u0001", "2020", null, "Example\u0000", ["title Invalid", "location Invalid"] },
                { _longText, "2020", null, _longText, ["title TooLong 200", "location TooLong 200"] },
            };
        }
    }

    /// <summary>
    /// A new role answers 200 with the role, its new id, the version 1 and no bullet, and stands at the end of the
    /// roles of its job in the library. It is one change set.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostRole_UnderAJob_GoesToTheEnd()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer added = await PostAsync(
                client: client,
                jobId: filled.JobIds[0],
                body: LibraryCalls.RoleBody(
                        title: "Architect",
                        start: "2021-04",
                        end: "2023",
                        location: "Another City"));
        JsonObject[] roles = await ReadRolesAsync(client: client);

        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        added.IsNoStore.ShouldBeTrue();
        Guid id = added.Body["id"].ShouldNotBeNull().GetValue<Guid>();
        added.ShouldHoldJson(expected: $$"""
                {
                  "id": "{{id}}",
                  "version": 1,
                  "createdAt": "{{added.Body["createdAt"]}}",
                  "title": "Architect",
                  "start": "2021-04",
                  "end": "2023",
                  "location": "Another City",
                  "bullets": []
                }
                """);
        IdsOf(items: roles).ShouldBe(expected: [filled.RoleIds[0], filled.RoleIds[1], id]);
        roles[2].ToJsonString().ShouldBe(expected: added.Body.ToJsonString());
        await ShouldHaveGrownAsync(factory: factory, filled: filled, before: before, items: 1, entries: 1);
    }

    /// <summary>
    /// A job of another user, one that is deleted and one that never was take no role: the three answers are the same
    /// 404, and neither library is changed.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostRole_UnderAJobOfAnotherUser_Answers404()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpClient other = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        LibraryFiller.Filled foreign = await LibraryFiller.SignInWithALibraryAsync(
                factory: factory,
                client: other,
                email: OtherEmail);
        await LibraryCalls.DeleteAsync(client: client, list: ApiRoutes.LibraryJobs, id: filled.JobIds[1], version: 1);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);
        IReadOnlyList<string> foreignBefore = await ReadRowsAsync(factory: factory, filled: foreign);
        List<string> answers = [];

        foreach (Guid jobId in (Guid[])[foreign.JobIds[0], filled.JobIds[1], Guid.NewGuid()])
        {
            LibraryAnswer answer = await PostAsync(
                    client: client,
                    jobId: jobId,
                    body: LibraryCalls.RoleBody(title: "Architect", start: "2021"));
            answer.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
            answers.Add(item: answer.WithoutTheTraceId());
        }

        answers.Distinct(comparer: StringComparer.Ordinal).ShouldHaveSingleItem();
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
        (await ReadRowsAsync(factory: factory, filled: foreign)).ShouldBe(expected: foreignBefore);
    }

    /// <summary>
    /// The dates of a role come back as they were sent, from the add and from the edit: a year alone, a month, no end,
    /// and dates in the future. An end in the year of its start is no end before it when one of the two has no month.
    /// </summary>
    /// <param name="start">The start.</param>
    /// <param name="end">The end, or nothing for a role the person still holds.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("1900", null)]
    [InlineData("2020-05", null)]
    [InlineData("2020", "2021-03")]
    [InlineData("2020-05", "2020-05")]
    [InlineData("2020-05", "2020")]
    [InlineData("2099-01", "2100-12")]
    public async Task PostRole_Dates_ComeBackAsSent(string start, string? end)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);

        LibraryAnswer added = await PostAsync(
                client: client,
                jobId: filled.JobIds[0],
                body: LibraryCalls.RoleBody(title: "Architect", start: start, end: end));
        LibraryAnswer edited = await PutAsync(
                client: client,
                id: filled.RoleIds[0],
                version: 1,
                role: LibraryCalls.RoleBody(title: "Architect", start: start, end: end));
        JsonObject[] roles = await ReadRolesAsync(client: client);

        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        edited.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: edited.Text);
        foreach (JsonObject role in (JsonObject[])[added.Body, edited.Body, roles[0], roles[2]])
        {
            role["start"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: start);
            (role["end"]?.GetValue<string>()).ShouldBe(expected: end);
            role.ContainsKey(propertyName: "end").ShouldBe(expected: end is not null);
        }
    }

    /// <summary>
    /// Values that break a rule answer 400 with every broken rule, from the add and from the edit, and nothing is
    /// stored: a missing title or start, a date in another form or out of the range, an end before the start, a control
    /// character and a text that is too long.
    /// </summary>
    /// <param name="title">The title, or nothing for a body without one.</param>
    /// <param name="start">The start, or nothing for a body without one.</param>
    /// <param name="end">The end, or nothing for a body without one.</param>
    /// <param name="location">The place of work, or nothing for a body without one.</param>
    /// <param name="expected">The field errors.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(WrongValues))]
    public async Task PostRole_DatesAndTextsThatBreakARule_Answers400WithTheFields(
            string? title,
            string? start,
            string? end,
            string? location,
            string[] expected)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer added = await PostAsync(
                client: client,
                jobId: filled.JobIds[0],
                body: LibraryCalls.RoleBody(title: title, start: start, end: end, location: location));
        LibraryAnswer edited = await PutAsync(
                client: client,
                id: filled.RoleIds[0],
                version: 1,
                role: LibraryCalls.RoleBody(title: title, start: start, end: end, location: location));

        added.ShouldNameTheFields(expected: expected);
        edited.ShouldNameTheFields(expected: expected);
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// An edit sends every value: one without an end makes the role the one the person still holds, and one without a
    /// place removes it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutRole_EndRemoved_IsCurrentAgain()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        JsonObject before = (await ReadRolesAsync(client: client))[0];

        LibraryAnswer edited = await PutAsync(
                client: client,
                id: filled.RoleIds[0],
                version: 1,
                role: LibraryCalls.RoleBody(title: "Engineer", start: "2020"));
        JsonObject after = (await ReadRolesAsync(client: client))[0];

        edited.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: edited.Text);
        foreach (string member in (string[])["end", "location"])
        {
            before.ContainsKey(propertyName: member).ShouldBeTrue(customMessage: member);
            edited.Body.ContainsKey(propertyName: member).ShouldBeFalse(customMessage: member);
            after.ContainsKey(propertyName: member).ShouldBeFalse(customMessage: member);
        }
    }

    /// <summary>
    /// An edit with the version the user saw answers the next version. The role keeps its id, its place and its
    /// bullets, which keep their versions.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutRole_SeenVersion_KeepsItsBulletsAndItsId()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        JsonObject expected = (await ReadRolesAsync(client: client))[0];

        LibraryAnswer edited = await PutAsync(
                client: client,
                id: filled.RoleIds[0],
                version: 1,
                role: LibraryCalls.RoleBody(
                        title: "Architect",
                        start: "2019-02",
                        end: "2022",
                        location: "Another City"));
        JsonObject[] roles = await ReadRolesAsync(client: client);

        edited.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: edited.Text);
        edited.IsNoStore.ShouldBeTrue();
        expected["version"] = 2;
        expected["title"] = "Architect";
        expected["start"] = "2019-02";
        expected["end"] = "2022";
        expected["location"] = "Another City";
        expected["bullets"].ShouldNotBeNull().AsArray().Count.ShouldBe(expected: 2);
        edited.ShouldHoldJson(expected: expected.ToJsonString());
        IdsOf(items: roles).ShouldBe(expected: filled.RoleIds.Take(count: 2));
        roles[0].ToJsonString().ShouldBe(expected: edited.Body.ToJsonString());
    }

    /// <summary>
    /// An edit with the values the role already has answers 200 with the same version, and stores and records nothing.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutRole_TheSameValues_KeepsTheVersion()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer answer = await PutAsync(
                client: client,
                id: filled.RoleIds[0],
                version: 1,
                role: LibraryCalls.RoleBody(
                        title: " Engineer ",
                        start: "2020",
                        end: "2021-03",
                        location: "Example  City"));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: answer.Text);
        answer.Body["version"].ShouldNotBeNull().GetValue<int>().ShouldBe(expected: 1);
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// An edit with another version than the stored one answers 409 with the code <c>ItemChanged</c> and changes
    /// nothing. An edit without a version is no body of the route.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutRole_OlderVersion_Answers409()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        Guid id = filled.RoleIds[0];
        await PutAsync(
                client: client,
                id: id,
                version: 1,
                role: LibraryCalls.RoleBody(title: "Typed in tab one", start: "2020"));
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer older = await PutAsync(
                client: client,
                id: id,
                version: 1,
                role: LibraryCalls.RoleBody(title: "Typed in tab two", start: "2020"));
        LibraryAnswer without = await LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Put,
                address: LibraryCalls.AddressOf(list: LibraryCalls.Roles, id: id),
                body: LibraryCalls.RoleBody(title: "Typed in tab two", start: "2020"));

        older.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ItemChanged");
        without.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest, customMessage: without.Text);
        without.Code.ShouldBeNull();
        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
    }

    /// <summary>
    /// The deletion of one of two roles answers 204 and takes the role with its two bullets out of the library, as one
    /// change set with an entry for each of the three. The other role stays.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DeleteRole_OneOfTwo_Answers204AndTakesItsBullets()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer deleted = await DeleteAsync(client: client, id: filled.RoleIds[0], version: 1);
        JsonObject[] roles = await ReadRolesAsync(client: client);

        deleted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: deleted.Text);
        deleted.IsNoStore.ShouldBeTrue();
        deleted.Text.ShouldBeEmpty();
        IdsOf(items: roles).ShouldBe(expected: [filled.RoleIds[1]]);
        await ShouldHaveGrownAsync(factory: factory, filled: filled, before: before, items: 0, entries: 3);
        LibraryAnswer bullet = await LibraryCalls.DeleteAsync(
                client: client,
                list: LibraryCalls.Bullets,
                id: filled.BulletIds[0],
                version: 1);
        bullet.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
    }

    /// <summary>
    /// The only role of a job cannot be deleted: the answer is 409 with the code <c>LastRole</c>, and the job keeps it.
    /// That holds for a job that always had one role and for one whose other role was deleted. Another version than the
    /// stored one is told first.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DeleteRole_TheLastOne_Answers409LastRoleAndKeepsIt()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        await DeleteAsync(client: client, id: filled.RoleIds[0], version: 1);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        foreach (Guid id in filled.RoleIds.Skip(count: 1))
        {
            LibraryAnswer last = await DeleteAsync(client: client, id: id, version: 1);
            LibraryAnswer changed = await DeleteAsync(client: client, id: id, version: 2);

            last.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "LastRole");
            changed.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ItemChanged");
        }

        (await ReadRowsAsync(factory: factory, filled: filled)).ShouldBe(expected: before);
        IdsOf(items: await ReadRolesAsync(client: client)).ShouldBe(expected: [filled.RoleIds[1]]);
    }

    /// <summary>
    /// A role of another user answers the 404 of a role that never was, also when it is the last one of its job: the
    /// answer does not tell that the role exists. Nothing of the other library is changed.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DeleteRole_OfAnotherUser_Answers404()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpClient other = factory.CreateClient();
        await SignInAsync(factory: factory, client: client);
        LibraryFiller.Filled foreign = await LibraryFiller.SignInWithALibraryAsync(
                factory: factory,
                client: other,
                email: OtherEmail);
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: foreign);

        LibraryAnswer unknown = await DeleteAsync(client: client, id: Guid.NewGuid(), version: 1);
        LibraryAnswer oneOfTwo = await DeleteAsync(client: client, id: foreign.RoleIds[0], version: 1);
        LibraryAnswer theLast = await DeleteAsync(client: client, id: foreign.RoleIds[2], version: 1);

        unknown.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        oneOfTwo.WithoutTheTraceId().ShouldBe(expected: unknown.WithoutTheTraceId());
        theLast.WithoutTheTraceId().ShouldBe(expected: unknown.WithoutTheTraceId());
        (await ReadRowsAsync(factory: factory, filled: foreign)).ShouldBe(expected: before);
    }

    /// <summary>
    /// A deletion uses the version that it names: another one than the stored one answers 409 with the code
    /// <c>ItemChanged</c> and deletes nothing, and the stored version then deletes the role.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DeleteRole_OlderVersion_Answers409()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled filled = await SignInAsync(factory: factory, client: client);
        Guid id = filled.RoleIds[0];
        await PutAsync(
                client: client,
                id: id,
                version: 1,
                role: LibraryCalls.RoleBody(title: "Architect", start: "2020"));
        IReadOnlyList<string> before = await ReadRowsAsync(factory: factory, filled: filled);

        LibraryAnswer older = await DeleteAsync(client: client, id: id, version: 1);
        LibraryAnswer newer = await DeleteAsync(client: client, id: id, version: 3);
        IReadOnlyList<string> after = await ReadRowsAsync(factory: factory, filled: filled);
        LibraryAnswer deleted = await DeleteAsync(client: client, id: id, version: 2);

        older.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ItemChanged");
        newer.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ItemChanged");
        after.ShouldBe(expected: before);
        deleted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: deleted.Text);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";

    private static readonly string _longText = new(c: 'a', count: 201);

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

    private static Task<LibraryAnswer> PostAsync(HttpClient client, Guid jobId, JsonObject body)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Post,
                address: LibraryCalls.RolesOf(jobId: jobId),
                body: body);
    }

    private static Task<LibraryAnswer> PutAsync(HttpClient client, Guid id, int version, JsonObject role)
    {
        return LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Put,
                address: LibraryCalls.AddressOf(list: LibraryCalls.Roles, id: id),
                body: LibraryCalls.EditRoleBody(version: version, role: role));
    }

    private static Task<LibraryAnswer> DeleteAsync(HttpClient client, Guid id, int version)
    {
        return LibraryCalls.DeleteAsync(client: client, list: LibraryCalls.Roles, id: id, version: version);
    }

    /// <summary>Reads the roles of the first job.</summary>
    private static async Task<JsonObject[]> ReadRolesAsync(HttpClient client)
    {
        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);
        JsonNode job = library.Body["jobs"].ShouldNotBeNull()[0].ShouldNotBeNull();
        JsonNode roles = job["roles"].ShouldNotBeNull();
        return [.. roles.AsArray().Select(selector: role => role.ShouldNotBeNull().AsObject())];
    }

    private static Guid[] IdsOf(JsonObject[] items)
    {
        return [.. items.Select(selector: item => item["id"].ShouldNotBeNull().GetValue<Guid>())];
    }
}
