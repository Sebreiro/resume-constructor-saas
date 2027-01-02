using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Protection;

/// <summary>
/// Proofs that a signed-in user gets nothing from another user, on a host where both have a full library and a filled
/// resume. They walk over the <see cref="MappedRoutes"/> of the host: a route without a session has to be on the list
/// of public routes of this class, and a route with one has to have a row in <see cref="RouteSamples"/>, so a later
/// route cannot be forgotten. Each id of each row is then taken from the other user.
/// </summary>
public sealed class WrongUserTests
{
    /// <summary>
    /// Gets a case for each id of each route: the route, and the name of the id that is taken from the other user. A
    /// route that takes several has one more case, in which all of them are, because one foreign id beside one of the
    /// caller can be refused only for not belonging together.
    /// </summary>
    public static TheoryData<string, string> ForeignIds
    {
        get
        {
            return
            [
                .. RouteSamples.All.SelectMany(
                        collectionSelector: NamesToTakeFromAnother,
                        resultSelector: (sample, names) => (sample.ToString(), names)),
            ];
        }
    }

    /// <summary>Gets the routes that take no id.</summary>
    public static TheoryData<string> RoutesWithoutAnId
    {
        get
        {
            return
            [
                .. RouteSamples.All.Where(predicate: sample => sample.Ids.Count == 0)
                        .Select(selector: sample => sample.ToString()),
            ];
        }
    }

    /// <summary>
    /// Every route under <c>/api/</c> that asks for no session is on the list of public routes, with its reason. Every
    /// other one answers a call without a session with 401.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryApiRoute_OfTheHost_NeedsASessionOrIsAListedPublicRoute()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();

        IReadOnlyList<MappedRoutes.MappedRoute> routes = MappedRoutes.ReadAll(factory: factory);

        UnlistedPublicRoutes(routes: routes).ShouldBeEmpty(customMessage: HowToListAPublicRoute);
        MappedRoutes.MappedRoute[] withASession = [.. routes.Where(predicate: route => route.NeedsSession)];
        withASession.ShouldNotBeEmpty();
        foreach (MappedRoutes.MappedRoute route in withASession)
        {
            (await CallWithoutASessionAsync(client: client, route: route)).ShouldBe(
                    expected: HttpStatusCode.Unauthorized,
                    customMessage: route.ToString());
        }
    }

    /// <summary>
    /// Every entry of the list of public routes is a mapped route that asks for no session, so the list holds no
    /// route that is gone or that is private by now.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryListedPublicRoute_OfTheHost_IsMappedAndNeedsNoSession()
    {
        await using var factory = new ResumeApiFactory();

        IEnumerable<string> mapped = MappedRoutes.ReadAll(factory: factory)
                .Where(predicate: route => !route.NeedsSession)
                .Select(selector: route => route.ToString());

        _publicRoutes.Keys.Except(second: mapped, comparer: StringComparer.Ordinal).ShouldBeEmpty();
        _publicRoutes.Values.ShouldAllBe(elementPredicate: reason => !string.IsNullOrWhiteSpace(value: reason));
    }

    /// <summary>
    /// Every route of user data, such as the library and the resumes, asks for a session. The list of public routes
    /// cannot make an exception for one.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryRouteOfUserData_OfTheHost_NeedsASession()
    {
        await using var factory = new ResumeApiFactory();

        IReadOnlyList<MappedRoutes.MappedRoute> routes = MappedRoutes.ReadAll(factory: factory);

        routes.Where(predicate: route => route.IsUnder(address: ApiRoutes.Library)).ShouldNotBeEmpty();
        routes.Where(predicate: route => route.IsUnder(address: ApiRoutes.Resumes)).ShouldNotBeEmpty();
        PublicRoutesOfUserData(routes: routes).ShouldBeEmpty();
    }

    /// <summary>
    /// Every mapped route that needs a session has a row in the table. The failure names the routes without one and
    /// says what to add.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryRouteWithASession_OfTheHost_HasARowInTheTable()
    {
        await using var factory = new ResumeApiFactory();

        IReadOnlyList<MappedRoutes.MappedRoute> routes = MappedRoutes.ReadAll(factory: factory);

        RouteSamples.RoutesWithoutARow(routes: routes).ShouldBeEmpty(customMessage: RouteSamples.HowToAddARow);
    }

    /// <summary>Every row of the table is a mapped route that needs a session, and no route has two rows.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryRowOfTheTable_OnTheHost_IsAMappedRoute()
    {
        await using var factory = new ResumeApiFactory();

        IEnumerable<string> mapped = MappedRoutes.ReadAll(factory: factory)
                .Where(predicate: route => route.NeedsSession)
                .Select(selector: route => route.ToString());

        string[] rows = [.. RouteSamples.All.Select(selector: sample => sample.ToString())];
        rows.ShouldBeUnique(comparer: StringComparer.Ordinal);
        rows.Except(second: mapped, comparer: StringComparer.Ordinal).ShouldBeEmpty();
    }

    /// <summary>
    /// Every row names exactly the ids that its call carries, in the address and in the body, or the reason why there
    /// is none. An id that a call carries and its row does not name would never be taken from the other user, and
    /// neither would one that the contract takes in the body and the call leaves out. So every id of the request schema
    /// in the published document, also an optional one, has to be in the body of the row, as one of the named ids. In a
    /// list whose elements may leave the id out, one element has to carry it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryRowOfTheTable_ItsCall_CarriesExactlyTheNamedIds()
    {
        IReadOnlyDictionary<string, Guid> ids = RouteSamples.IdsOf(resume: new ResumeFiller.Filled(
                resumeId: Guid.NewGuid(),
                library: new LibraryFiller.Filled(
                        libraryId: Guid.NewGuid(),
                        ids:
                        [
                            .. Enumerable.Range(start: 0, count: LibraryFiller.ItemsOfAFullLibrary)
                                    .Select(selector: _ => Guid.NewGuid()),
                        ])));
        await using var factory = new ResumeApiFactory();
        JsonObject document = await ContractIds.ReadDocumentAsync(factory: factory);

        foreach (RouteSample sample in RouteSamples.All)
        {
            using HttpRequestMessage request = sample.CreateRequest(ids: ids);
            string body = request.Content is null
                    ? string.Empty
                    : await request.Content.ReadAsStringAsync(
                            cancellationToken: TestContext.Current.CancellationToken);
            string call = $"{request.RequestUri} {body}";

            ids.Where(predicate: id => Holds(text: call, id: id.Value)).Select(selector: id => id.Key)
                    .Order(comparer: StringComparer.Ordinal)
                    .ShouldBe(
                            expected: sample.Ids.Order(comparer: StringComparer.Ordinal),
                            customMessage: sample.ToString());
            string.IsNullOrWhiteSpace(value: sample.ReasonWithoutIds).ShouldBe(
                    expected: sample.Ids.Count > 0,
                    customMessage: sample.ToString());
            ContractIds.FindUnnamed(
                    document: document,
                    operation: sample.FindIn(document: document),
                    body: body.Length == 0 ? null : JsonNode.Parse(json: body),
                    named: ids.Values)
                    .ShouldBeEmpty(customMessage: $"The body of {sample} lacks an id that the contract takes.");
        }
    }

    /// <summary>
    /// The ids that a contract takes are found at every depth, here on a document of the test: a member, an optional
    /// object behind a reference, and the objects of a list. A body that lacks one gives its place without a text.
    /// </summary>
    [Fact]
    public void ContractIds_MemberListAndNestedObject_AreAllFound()
    {
        JsonObject document = JsonNode.Parse(json: """
                {
                  "components": {"schemas": {
                    "Target": {"type": "object", "properties": {"jobId": {"type": "string", "format": "uuid"}}},
                    "Move": {"type": "object", "properties": {
                      "title": {"type": "string"},
                      "roleId": {"type": "string", "format": "uuid"},
                      "target": {"oneOf": [{"type": "null"}, {"$ref": "#/components/schemas/Target"}]},
                      "parts": {"type": "array", "items": {"$ref": "#/components/schemas/Target"}}
                    }}
                  }},
                  "operation": {"requestBody": {"content": {"application/json": {
                    "schema": {"$ref": "#/components/schemas/Move"}
                  }}}}
                }
                """).ShouldNotBeNull().AsObject();
        JsonObject operation = document["operation"].ShouldNotBeNull().AsObject();

        ContractIds.Find(
                document: document,
                operation: operation,
                body: JsonNode.Parse(json: """{"roleId":"r","target":{"jobId":"t"},"parts":[{"jobId":"p"},{}]}"""))
                .ShouldBe(expected:
                [
                    ("body.roleId", "r"),
                    ("body.target.jobId", "t"),
                    ("body.parts[].jobId", "p"),
                    ("body.parts[].jobId", null),
                ]);
        ContractIds.Find(document: document, operation: operation, body: new JsonObject())
                .ShouldBe(expected: [("body.roleId", null), ("body.target.jobId", null), ("body.parts[].jobId", null)]);
    }

    /// <summary>
    /// An id that the elements of a list may leave out is there when one element of the same list carries it. A list
    /// without one, an id that every element must carry and an id that is none of the named ones are still found, here
    /// on a document of the test.
    /// </summary>
    /// <param name="schema">The name of the schema of the body, which says what its list holds.</param>
    /// <param name="body">The body, in which <c>{known}</c> stands for the one named id.</param>
    /// <param name="expected">The places that are found.</param>
    [Theory]
    [InlineData("Optional", """{"list":[{"itemId":"{known}"},{}]}""", new string[0])]
    [InlineData("Optional", """{"list":[{},{}]}""", new[] { ItemPlace, ItemPlace })]
    [InlineData("Optional", """{"list":[]}""", new[] { ItemPlace })]
    [InlineData("Optional", "{}", new[] { ItemPlace })]
    [InlineData("Optional", """{"list":[{"itemId":"nobody"},{}]}""", new[] { ItemPlace })]
    [InlineData("Required", """{"list":[{"itemId":"{known}"},{}]}""", new[] { ItemPlace })]
    [InlineData("Nested", """{"list":[{"list":[{"itemId":"{known}"},{}]},{"list":[{}]}]}""", new[] { InnerPlace })]
    [InlineData("Alone", "{}", new[] { "body.itemId" })]
    public void ContractIds_IdInAList_IsThereWhenTheListCarriesIt(string schema, string body, string[] expected)
    {
        var known = Guid.NewGuid();
        JsonObject document = JsonNode.Parse(json: """
                {
                  "components": {"schemas": {
                    "Alone": {"properties": {"itemId": {"format": "uuid"}}},
                    "AlwaysThere": {"required": ["itemId"], "properties": {"itemId": {"format": "uuid"}}},
                    "Optional": {"required": ["list"], "properties": {
                      "list": {"type": "array", "items": {"$ref": "#/components/schemas/Alone"}}
                    }},
                    "Required": {"required": ["list"], "properties": {
                      "list": {"type": "array", "items": {"$ref": "#/components/schemas/AlwaysThere"}}
                    }},
                    "Nested": {"required": ["list"], "properties": {
                      "list": {"type": "array", "items": {"$ref": "#/components/schemas/Optional"}}
                    }}
                  }},
                  "operation": {"requestBody": {"content": {"application/json": {
                    "schema": {"$ref": "#/components/schemas/{schema}"}
                  }}}}
                }
                """.Replace(
                        oldValue: "{schema}",
                        newValue: schema,
                        comparisonType: StringComparison.Ordinal)).ShouldNotBeNull().AsObject();

        IReadOnlyList<string> found = ContractIds.FindUnnamed(
                document: document,
                operation: document["operation"].ShouldNotBeNull().AsObject(),
                body: JsonNode.Parse(json: body.Replace(
                        oldValue: "{known}",
                        newValue: known.ToString(),
                        comparisonType: StringComparison.Ordinal)),
                named: [known]);

        found.ShouldBe(expected: expected);
    }

    /// <summary>
    /// The checks that find a forgotten route are proved on a host of the test, which maps one more route with a
    /// session, one more without, and one without under the address of each kind of user data: each check names its
    /// route. An address that nobody named counts as user data.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Table_RouteThatNobodyListed_IsFound()
    {
        await using var factory = new ResumeApiFactory(testServices: services => MappedRoutes.AddTo(
                services: services,
                map: MapForgottenRoutes));

        IReadOnlyList<MappedRoutes.MappedRoute> routes = MappedRoutes.ReadAll(factory: factory);

        RouteSamples.RoutesWithoutARow(routes: routes).ShouldContain(
                expected: $"DELETE {ForgottenRoute}",
                comparer: StringComparer.Ordinal);
        UnlistedPublicRoutes(routes: routes).ShouldContain(
                expected: $"GET {ForgottenPublicRoute}",
                comparer: StringComparer.Ordinal);
        PublicRoutesOfUserData(routes: routes).ShouldBe(
                expected: [$"GET {ForgottenPublicRoute}", $"GET {PublicLibraryRoute}", $"GET {PublicResumeRoute}"],
                ignoreOrder: true);
    }

    /// <summary>
    /// A call that carries the named ids of another user, and everything else of the caller, answers 404 with the code
    /// <c>NotFound</c>. A caller can see no difference to the answer for ids that nobody has, in the status, the
    /// headers or the body, apart from the trace id of the request. No cache may keep the answer. No row of either user
    /// changes, their revisions and changes included. Both libraries and both resumes hold the same versions, so no
    /// version can be what the call is refused for. An item or a resume of the caller that was deleted is answered in
    /// the same way.
    /// </summary>
    /// <param name="route">The name of the route.</param>
    /// <param name="names">The names of the ids that are taken from the other user.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(ForeignIds))]
    public async Task EveryIdOfEveryRoute_OfAnotherUser_Answers404AndChangesNothingOfBoth(string route, string names)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient first = factory.CreateClient();
        using HttpClient caller = factory.CreateClient();
        IReadOnlyDictionary<string, Guid> foreign = await SignInAsync(
                factory: factory,
                client: first,
                email: Email);
        IReadOnlyDictionary<string, Guid> own = await SignInAsync(
                factory: factory,
                client: caller,
                email: OtherEmail);
        IReadOnlyList<string> before = await ReadRowsOfBothAsync(factory: factory, first: foreign, second: own);
        RouteSample sample = RouteSamples.Find(route: route);

        LibraryAnswer ofAnotherUser = await sample.SendAsync(
                client: caller,
                ids: Replace(ids: own, names: names, valueOf: name => foreign[name]));
        LibraryAnswer ofNobody = await sample.SendAsync(
                client: caller,
                ids: Replace(ids: own, names: names, valueOf: _ => Guid.NewGuid()));

        ofAnotherUser.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        ofAnotherUser.IsNoStore.ShouldBeTrue();
        ofAnotherUser.WithoutTheTraceId().ShouldBe(expected: ofNobody.WithoutTheTraceId());
        StoredLibraryRows.CountOf(rows: before, table: "library_item").ShouldBe(
                expected: 2 * LibraryFiller.ItemsOfAFullLibrary);
        StoredLibraryRows.CountOf(rows: before, table: "resume").ShouldBe(expected: 2);
        (await ReadRowsOfBothAsync(factory: factory, first: foreign, second: own)).ShouldBe(expected: before);
        await ShouldAnswerDeletedItemsAsync(
                factory: factory,
                caller: caller,
                sample: sample,
                own: own,
                names: names,
                expected: ofNobody);
    }

    /// <summary>
    /// A route that takes no id reaches its work for the caller, answers with no id of the other user, and changes
    /// neither the library nor the account of that one.
    /// </summary>
    /// <param name="route">The name of the route.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(RoutesWithoutAnId))]
    public async Task EveryRouteWithoutAnId_CalledByAnotherUser_ChangesNothingOfTheFirst(string route)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient first = factory.CreateClient();
        using HttpClient caller = factory.CreateClient();
        IReadOnlyDictionary<string, Guid> foreign = await SignInAsync(
                factory: factory,
                client: first,
                email: Email);
        IReadOnlyDictionary<string, Guid> own = await SignInAsync(
                factory: factory,
                client: caller,
                email: OtherEmail);
        Guid firstId = foreign[RouteSamples.LibraryId];
        IReadOnlyList<string> rows = await StoredLibraryRows.ReadAsync(factory: factory, accountId: firstId);
        string account = await ReadAccountAsync(factory: factory, accountId: firstId);

        LibraryAnswer answer = await RouteSamples.Find(route: route).SendAsync(client: caller, ids: own);

        _reached.ShouldContain(expected: answer.StatusCode, customMessage: answer.Text);
        foreign.Where(predicate: id => Holds(text: answer.Text, id: id.Value)).ShouldBeEmpty();
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: firstId)).ShouldBe(expected: rows);
        (await ReadAccountAsync(factory: factory, accountId: firstId)).ShouldBe(expected: account);
    }

    /// <summary>
    /// A user who stored nothing reads an empty library, whatever another user stored, and after a save only the own
    /// profile. The answer of the other user stays as it was.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetLibrary_AnotherUser_ShowsItsOwnLibraryOnly()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpClient other = factory.CreateClient();
        await SignInAsync(factory: factory, client: client, email: Email);
        Guid otherId = await LibraryCalls.SignInNewAsync(factory: factory, client: other, email: OtherEmail);
        LibraryAnswer before = await LibraryCalls.GetLibraryAsync(client: client);

        LibraryAnswer empty = await LibraryCalls.GetLibraryAsync(client: other);
        LibraryAnswer saved = await LibraryCalls.PutProfileAsync(
                client: other,
                body: LibraryCalls.ProfileBody(libraryId: otherId, fullName: "Grace Example"));
        LibraryAnswer own = await LibraryCalls.GetLibraryAsync(client: other);
        LibraryAnswer after = await LibraryCalls.GetLibraryAsync(client: client);

        empty.ShouldHoldJson(expected: $$"""{"libraryId": "{{otherId}}", {{NoItems}}}""");
        saved.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        own.ShouldHoldJson(expected: $$"""
                {
                  "libraryId": "{{otherId}}",
                  "profile": {"version": 1, "fullName": "Grace Example"},
                  {{NoItems}}
                }
                """);
        before.Text.ShouldContain(expected: "Ada Example");
        after.Text.ShouldBe(expected: before.Text);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";
    private const string ApiAddress = "/api";
    private const string ForgottenRoute = "/api/test/forgotten/{itemId:guid}";
    private const string ForgottenPublicRoute = "/api/test/forgotten-public";
    private const string PublicLibraryRoute = ApiRoutes.Library + "/forgotten-public";
    private const string PublicResumeRoute = ApiRoutes.Resumes + "/forgotten-public";
    private const char NameSeparator = '+';
    private const string ItemPlace = "body.list[].itemId";
    private const string InnerPlace = "body.list[].list[].itemId";

    /// <summary>The lists of a library without an item, as members of its JSON.</summary>
    private const string NoItems =
            """
            "contacts": [], "jobs": [], "summaries": [], "education": [], "skillGroups": [], "spokenLanguages": [],
            "projects": [], "certifications": [], "customSections": []
            """;

    private const string HowToListAPublicRoute =
            "Each route named here asks for no session. Give it RequireAuthorization(), or add it with its reason to "
                    + "the list of public routes in WrongUserTests.";

    private const string HowToDeleteAnItem =
            "Each name here is an item or a resume that a row of RouteSamples names. Add the address under which a "
                    + "user deletes it to the list of deletions in WrongUserTests.";

    /// <summary>The routes under <c>/api/</c> that ask for no session, each with the reason.</summary>
    private static readonly Dictionary<string, string> _publicRoutes = new(comparer: StringComparer.Ordinal)
    {
        ["GET " + ApiRoutes.ServiceStatus] =
                "The app asks it before anybody signs in, and it answers nothing about a user.",
        ["POST " + ApiRoutes.AccountSignUp] =
                "A visitor has no account yet.",
        ["POST " + ApiRoutes.AccountVerifyEmail] =
                "The token of the link stands in for the session.",
        ["POST " + ApiRoutes.AccountResendVerification] =
                "An account that is not verified cannot sign in.",
        ["POST " + ApiRoutes.AccountSignIn] =
                "It starts the session.",
        ["GET " + ApiRoutes.AccountSession] =
                "It tells whether there is a session.",
        ["POST " + ApiRoutes.AccountSignOut] =
                "A browser whose session is over signs out too.",
        ["POST " + ApiRoutes.AccountForgotPassword] =
                "A user without the password cannot sign in.",
        ["POST " + ApiRoutes.AccountResetPassword] =
                "The token of the link stands in for the session.",
        ["POST " + ApiRoutes.AccountGoogleStart] =
                "It starts a sign-in, and asks for the session itself when it connects an account.",
        ["GET " + ApiRoutes.AccountGoogleCallback] =
                "The identity provider sends the browser here, and the flow cookie proves the browser.",
        ["GET " + ApiRoutes.AccountGooglePendingSignUp] =
                "The visitor has no account yet, and a cookie holds the sign-up.",
        ["POST " + ApiRoutes.AccountGoogleSignUp] =
                "The visitor has no account yet, and a cookie holds the sign-up.",
    };

    /// <summary>
    /// The address under which a user deletes each item and the resume that a row can name. A parent stands before the
    /// items under it, so no deletion is refused for the last role of a job.
    /// </summary>
    private static readonly (string Name, string List)[] _deletions =
    [
        (RouteSamples.JobId, ApiRoutes.LibraryJobs),
        (RouteSamples.SecondJobId, ApiRoutes.LibraryJobs),
        (RouteSamples.RoleId, LibraryCalls.Roles),
        (RouteSamples.SecondRoleId, LibraryCalls.Roles),
        (RouteSamples.BulletId, LibraryCalls.Bullets),
        (RouteSamples.SecondBulletId, LibraryCalls.Bullets),
        (RouteSamples.ContactId, ApiRoutes.LibraryContacts),
        (RouteSamples.SecondContactId, ApiRoutes.LibraryContacts),
        (RouteSamples.SummaryId, ApiRoutes.LibrarySummaries),
        (RouteSamples.SecondSummaryId, ApiRoutes.LibrarySummaries),
        (RouteSamples.EducationId, ApiRoutes.LibraryEducation),
        (RouteSamples.SecondEducationId, ApiRoutes.LibraryEducation),
        (RouteSamples.ProjectId, ApiRoutes.LibraryProjects),
        (RouteSamples.SecondProjectId, ApiRoutes.LibraryProjects),
        (RouteSamples.CertificationId, ApiRoutes.LibraryCertifications),
        (RouteSamples.SecondCertificationId, ApiRoutes.LibraryCertifications),
        (RouteSamples.SpokenLanguageId, ApiRoutes.LibrarySpokenLanguages),
        (RouteSamples.SecondSpokenLanguageId, ApiRoutes.LibrarySpokenLanguages),
        (RouteSamples.SkillGroupId, ApiRoutes.LibrarySkillGroups),
        (RouteSamples.SecondSkillGroupId, ApiRoutes.LibrarySkillGroups),
        (RouteSamples.SkillId, LibraryCalls.Skills),
        (RouteSamples.SecondSkillId, LibraryCalls.Skills),
        (RouteSamples.CustomSectionId, ApiRoutes.LibraryCustomSections),
        (RouteSamples.SecondCustomSectionId, ApiRoutes.LibraryCustomSections),
        (RouteSamples.CustomItemId, LibraryCalls.CustomItems),
        (RouteSamples.SecondCustomItemId, LibraryCalls.CustomItems),
        (RouteSamples.ResumeId, ApiRoutes.Resumes),
    ];

    /// <summary>
    /// The answers that show that a call without an id reached the work of its route: it was done, or the account of
    /// the caller is in no state for it.
    /// </summary>
    private static readonly HttpStatusCode[] _reached =
    [
        HttpStatusCode.OK,
        HttpStatusCode.NoContent,
        HttpStatusCode.Conflict,
    ];

    /// <summary>
    /// Deletes the named items as their own user and makes the call with their ids: the answer is the one for ids that
    /// nobody has, and the call stores nothing. The id of the library names no item and cannot be deleted.
    /// </summary>
    private static async Task ShouldAnswerDeletedItemsAsync(
            ResumeApiFactory factory,
            HttpClient caller,
            RouteSample sample,
            IReadOnlyDictionary<string, Guid> own,
            string names,
            LibraryAnswer expected)
    {
        Guid libraryId = own[RouteSamples.LibraryId];
        string[] items = [.. names.Split(separator: NameSeparator).Where(predicate: name => own[name] != libraryId)];
        if (items.Length == 0)
        {
            return;
        }

        await DeleteAsync(client: caller, own: own, items: items);
        IReadOnlyList<string> before = await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId);

        LibraryAnswer ofDeletedItems = await sample.SendAsync(client: caller, ids: own);

        ofDeletedItems.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        ofDeletedItems.WithoutTheTraceId().ShouldBe(expected: expected.WithoutTheTraceId());
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: libraryId)).ShouldBe(expected: before);
    }

    /// <summary>
    /// Deletes items and resumes through their routes. An item can be gone already, with the one it stands under. At
    /// the end neither the library of the user nor the list of its resumes shows any of them.
    /// </summary>
    private static async Task DeleteAsync(
            HttpClient client,
            IReadOnlyDictionary<string, Guid> own,
            string[] items)
    {
        items.Except(second: _deletions.Select(selector: item => item.Name), comparer: StringComparer.Ordinal)
                .ShouldBeEmpty(customMessage: HowToDeleteAnItem);
        foreach ((string name, string list) in _deletions)
        {
            if (!items.Contains(value: name, comparer: StringComparer.Ordinal))
            {
                continue;
            }

            LibraryAnswer deleted = await LibraryCalls.DeleteAsync(
                    client: client,
                    list: list,
                    id: own[name],
                    version: 1);
            deleted.StatusCode.ShouldBeOneOf(expected: [HttpStatusCode.NoContent, HttpStatusCode.NotFound]);
        }

        LibraryAnswer library = await LibraryCalls.GetLibraryAsync(client: client);
        library.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        items.Where(predicate: name => Holds(text: library.Text, id: own[name])).ShouldBeEmpty();
        LibraryAnswer resumes = await ResumeCalls.ListAsync(client: client);
        resumes.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        items.Where(predicate: name => Holds(text: resumes.Text, id: own[name])).ShouldBeEmpty();
    }

    private static IEnumerable<string> NamesToTakeFromAnother(RouteSample sample)
    {
        return sample.Ids.Count > 1
                ? [.. sample.Ids, string.Join(separator: NameSeparator, values: sample.Ids)]
                : sample.Ids;
    }

    private static string[] UnlistedPublicRoutes(IReadOnlyList<MappedRoutes.MappedRoute> routes)
    {
        return
        [
            .. routes.Where(predicate: route => !route.NeedsSession && route.IsUnder(address: ApiAddress))
                    .Select(selector: route => route.ToString())
                    .Except(second: _publicRoutes.Keys, comparer: StringComparer.Ordinal),
        ];
    }

    private static string[] PublicRoutesOfUserData(IReadOnlyList<MappedRoutes.MappedRoute> routes)
    {
        return
        [
            .. routes.Where(predicate: route => !route.NeedsSession && RouteSamples.IsOfUserData(route: route))
                    .Select(selector: route => route.ToString()),
        ];
    }

    private static void MapForgottenRoutes(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapDelete(pattern: ForgottenRoute, handler: (Guid itemId) => TypedResults.Ok(value: itemId))
                .RequireAuthorization();
        endpoints.MapGet(pattern: ForgottenPublicRoute, handler: () => TypedResults.NoContent());
        endpoints.MapGet(pattern: PublicLibraryRoute, handler: () => TypedResults.NoContent());
        endpoints.MapGet(pattern: PublicResumeRoute, handler: () => TypedResults.NoContent());
    }

    private static async Task<HttpStatusCode> CallWithoutASessionAsync(
            HttpClient client,
            MappedRoutes.MappedRoute route)
    {
        using var request = new HttpRequestMessage(method: route.Method, requestUri: route.Path);
        using HttpResponseMessage response = await client.SendAsync(
                request: request,
                cancellationToken: TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    private static async Task<IReadOnlyDictionary<string, Guid>> SignInAsync(
            ResumeApiFactory factory,
            HttpClient client,
            string email)
    {
        return RouteSamples.IdsOf(resume: await ResumeFiller.SignInWithAResumeAsync(
                factory: factory,
                client: client,
                email: email));
    }

    private static Dictionary<string, Guid> Replace(
            IReadOnlyDictionary<string, Guid> ids,
            string names,
            Func<string, Guid> valueOf)
    {
        var replaced = new Dictionary<string, Guid>(collection: ids, comparer: StringComparer.Ordinal);
        foreach (string name in names.Split(separator: NameSeparator))
        {
            replaced[name] = valueOf(name);
        }

        return replaced;
    }

    private static bool Holds(string? text, Guid id)
    {
        return text?.Contains(value: id.ToString(), comparisonType: StringComparison.OrdinalIgnoreCase) is true;
    }

    private static async Task<IReadOnlyList<string>> ReadRowsOfBothAsync(
            ResumeApiFactory factory,
            IReadOnlyDictionary<string, Guid> first,
            IReadOnlyDictionary<string, Guid> second)
    {
        return
        [
            .. await StoredLibraryRows.ReadAsync(factory: factory, accountId: first[RouteSamples.LibraryId]),
            .. await StoredLibraryRows.ReadAsync(factory: factory, accountId: second[RouteSamples.LibraryId]),
        ];
    }

    private static async Task<string> ReadAccountAsync(WebApplicationFactory<Program> factory, Guid accountId)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        StoredAccount account = await context.Set<StoredAccount>()
                .AsNoTracking()
                .SingleAsync(
                        predicate: account => account.Id == accountId,
                        cancellationToken: TestContext.Current.CancellationToken);
        return JsonSerializer.Serialize(value: account);
    }
}
