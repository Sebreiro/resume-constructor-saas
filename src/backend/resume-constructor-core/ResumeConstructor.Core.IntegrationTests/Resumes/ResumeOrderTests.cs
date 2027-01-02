using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using ResumeConstructor.Core.IntegrationTests.Protection;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Resumes;

/// <summary>
/// Proofs of the routes that give a resume an order of its own: for the items of one list and for its sections. An
/// order holds only when it names exactly the whole of it. It says nothing about a tick, and one that is refused stores
/// nothing. What holds for every order is proved for each route of the table, and a new route without an entry there
/// fails a test.
/// </summary>
public sealed class ResumeOrderTests
{
    /// <summary>Gets the patterns of the routes, one case for each entry of the table.</summary>
    public static TheoryData<string> Routes
    {
        get { return [.. _routes.Select(selector: route => route.Pattern)]; }
    }

    /// <summary>
    /// Every mapped route of a resume that stores an order has an entry in the table of this class, and every entry has
    /// its route, so the proofs for every order run for each of them. The failure names the route.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryOrderRoute_OfAResume_HasAnEntryInTheTable()
    {
        await using var factory = new ResumeApiFactory();

        IEnumerable<string> mapped = MappedRoutes.ReadAll(factory: factory)
                .Where(predicate: route => route.ChangesSomething && route.IsUnder(address: ApiRoutes.Resumes))
                .Select(selector: route => route.ToString())
                .Where(predicate: route => route.EndsWith(value: "/order", comparisonType: StringComparison.Ordinal));

        _routes.Select(selector: route => MappedRoutes.MappedRoute.NameOf(
                method: HttpMethod.Put,
                pattern: route.Pattern))
                .Order(comparer: StringComparer.Ordinal)
                .ShouldBe(
                        expected: mapped.Order(comparer: StringComparer.Ordinal),
                        customMessage: "Every route that stores an order of a resume has one entry in this table.");
    }

    /// <summary>
    /// The same order again, as after an answer that got lost, is done with the same revision. It writes no row and no
    /// change.
    /// </summary>
    /// <param name="pattern">The pattern of the route.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(Routes))]
    public async Task PutOrder_TheSameAgain_AnswersTheSameAndWritesNothing(string pattern)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        OrderRoute route = Find(pattern: pattern);
        (LibraryFiller.Filled library, Guid id) = await ResumeCalls.SignInWithAnEmptyResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        LibraryAnswer first = await route.SendAsync(client: client, resumeId: id, library: library);
        LibraryAnswer read = await ResumeCalls.GetAsync(client: client, resumeId: id);
        IReadOnlyList<string> stored = await StoredLibraryRows.ReadAsync(
                factory: factory,
                accountId: library.LibraryId);

        LibraryAnswer again = await route.SendAsync(client: client, resumeId: id, library: library);

        first.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: first.Text);
        RevisionOf(answer: first).ShouldBe(expected: 2);
        again.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: again.Text);
        RevisionOf(answer: again).ShouldBe(expected: 2);
        (await ResumeCalls.GetAsync(client: client, resumeId: id)).Text.ShouldBe(expected: read.Text);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: library.LibraryId)).ShouldBe(expected: stored);
    }

    /// <summary>
    /// An order from a tab that has not seen what another tab of the same session added answers 409 with the code
    /// <c>OrderChanged</c>, and the order from before stays.
    /// </summary>
    /// <param name="pattern">The pattern of the route.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(Routes))]
    public async Task PutOrder_ItemAddedInAnotherTab_Answers409AndStoresNothing(string pattern)
    {
        await using var factory = new ResumeApiFactory();
        var session = new CookieContainer();
        using HttpClient client = TabOf(factory: factory, session: session);
        using HttpClient otherTab = TabOf(factory: factory, session: session);
        OrderRoute route = Find(pattern: pattern);
        (LibraryFiller.Filled library, Guid id) = await ResumeCalls.SignInWithAnEmptyResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        await route.SendAsync(client: client, resumeId: id, library: library);
        LibraryAnswer before = await ResumeCalls.GetAsync(client: client, resumeId: id);
        await PostAsync(client: otherTab, address: route.List, body: route.NewItemOf(library.LibraryId));

        LibraryAnswer refused = await route.SendAsync(client: client, resumeId: id, library: library);

        refused.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "OrderChanged");
        RevisionOf(answer: before).ShouldBe(expected: 2);
        (await ResumeCalls.GetAsync(client: client, resumeId: id)).Text.ShouldBe(expected: before.Text);
    }

    /// <summary>
    /// An order that still names what another tab of the same session deleted answers 404, and nothing of it is stored.
    /// </summary>
    /// <param name="pattern">The pattern of the route.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(Routes))]
    public async Task PutOrder_ItemDeletedInAnotherTab_Answers404AndStoresNothing(string pattern)
    {
        await using var factory = new ResumeApiFactory();
        var session = new CookieContainer();
        using HttpClient client = TabOf(factory: factory, session: session);
        using HttpClient otherTab = TabOf(factory: factory, session: session);
        OrderRoute route = Find(pattern: pattern);
        (LibraryFiller.Filled library, Guid id) = await ResumeCalls.SignInWithAnEmptyResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        LibraryAnswer before = await ResumeCalls.GetAsync(client: client, resumeId: id);
        LibraryAnswer deleted = await LibraryCalls.DeleteAsync(
                client: otherTab,
                list: route.List,
                id: route.ItemOf(library),
                version: 1);

        LibraryAnswer refused = await route.SendAsync(client: client, resumeId: id, library: library);

        deleted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: deleted.Text);
        refused.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        (await ResumeCalls.GetAsync(client: client, resumeId: id)).Text.ShouldBe(expected: before.Text);
    }

    /// <summary>
    /// The roles of a job, turned round, are stored with their places from 1 on and read back. The order belongs to the
    /// resume: the library stays as it is.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task OrderItems_RolesTurnedRound_StoresThePlacesAndLeavesTheLibrary()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        (LibraryFiller.Filled library, Guid id) = await ResumeCalls.SignInWithAnEmptyResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        (Guid role, Guid secondRole) = (library.RoleIds[0], library.RoleIds[1]);
        LibraryAnswer before = await LibraryCalls.GetLibraryAsync(client: client);

        LibraryAnswer ordered = await ResumeCalls.OrderItemsAsync(client: client, resumeId: id, secondRole, role);

        string[] rows = [ResumeCalls.Row(itemId: secondRole, position: 1), ResumeCalls.Row(itemId: role, position: 2)];
        ResumeCalls.ShouldHoldRows(answer: ordered, revision: 2, items: rows);
        ordered.IsNoStore.ShouldBeTrue();
        ResumeCalls.ShouldHoldRows(
                answer: await ResumeCalls.GetAsync(client: client, resumeId: id),
                revision: 2,
                items: rows);
        (await LibraryCalls.GetLibraryAsync(client: client)).Text.ShouldBe(expected: before.Text);
    }

    /// <summary>
    /// A list with an item that is in, one that is left out and one the resume says nothing about gets a place for
    /// each. The first two keep their word, and the third one gets none.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task OrderItems_TickedLeftOutAndUntouched_GivesAPlaceAndNoWord()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        (LibraryFiller.Filled library, Guid id) = await ResumeCalls.SignInWithAnEmptyResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        (Guid ticked, Guid leftOut) = (library.ContactIds[0], library.ContactIds[1]);
        Guid untouched = await PostAsync(
                client: client,
                address: ApiRoutes.LibraryContacts,
                body: NewContactOf(libraryId: library.LibraryId));
        await ResumeCalls.ShowAsync(client: client, resumeId: id, isShown: true, ticked);
        await ResumeCalls.ShowAsync(client: client, resumeId: id, isShown: false, leftOut);

        LibraryAnswer ordered = await ResumeCalls.OrderItemsAsync(
                client: client,
                resumeId: id,
                untouched,
                leftOut,
                ticked);

        ResumeCalls.ShouldHoldRows(
                answer: ordered,
                revision: 4,
                ResumeCalls.Row(itemId: untouched, position: 1),
                ResumeCalls.Row(itemId: leftOut, isShown: false, position: 2),
                ResumeCalls.Row(itemId: ticked, isShown: true, position: 3));
    }

    /// <summary>A list with one item can be ordered too: the only role of a job gets the first place.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task OrderItems_ListWithOneItem_GivesItTheFirstPlace()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        (LibraryFiller.Filled library, Guid id) = await ResumeCalls.SignInWithAnEmptyResumeAsync(
                factory: factory,
                client: client,
                email: Email);

        LibraryAnswer ordered = await ResumeCalls.OrderItemsAsync(client: client, resumeId: id, library.RoleIds[2]);

        ResumeCalls.ShouldHoldRows(
                answer: ordered,
                revision: 2,
                ResumeCalls.Row(itemId: library.RoleIds[2], position: 1));
    }

    /// <summary>
    /// Items that are no one list are refused, and the resume keeps every place it has: all roles of two jobs and the
    /// items of two kinds answer 409, and both own sections, whose order is the one of the sections, answer 404.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task OrderItems_ItemsOfTwoListsOrOwnSections_AreRefusedAndStoreNothing()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        ResumeFiller.Filled filled = await ResumeFiller.SignInWithAResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        LibraryFiller.Filled library = filled.Library;
        LibraryAnswer before = await ResumeCalls.GetAsync(client: client, resumeId: filled.ResumeId);
        (Guid[] Items, HttpStatusCode Status, string Code)[] orders =
        [
            ([.. library.RoleIds], HttpStatusCode.Conflict, "OrderChanged"),
            ([.. library.JobIds, .. library.SummaryIds], HttpStatusCode.Conflict, "OrderChanged"),
            ([.. library.CustomSectionIds], HttpStatusCode.NotFound, "NotFound"),
            ([.. library.JobIds, library.CustomSectionIds[0]], HttpStatusCode.NotFound, "NotFound"),
        ];

        foreach ((Guid[] items, HttpStatusCode status, string code) in orders)
        {
            LibraryAnswer refused = await ResumeCalls.OrderItemsAsync(
                    client: client,
                    resumeId: filled.ResumeId,
                    itemIds: items);

            refused.ShouldRefuse(statusCode: status, code: code);
            (await ResumeCalls.GetAsync(client: client, resumeId: filled.ResumeId)).Text
                    .ShouldBe(expected: before.Text);
        }
    }

    /// <summary>
    /// The greatest list there can be, 200 items, is ordered by one request. 201 ids answer 400 with the field and the
    /// bound, and the order from before stays.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task OrderItems_200And201Items_AreStoredAndRefusedWithTheBound()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        Guid[] items = await ResumeCalls.AddItemsAsync(
                factory: factory,
                accountId: accountId,
                count: 200,
                add: (library, seed, index) => library.Add(
                        seed: seed,
                        values: SummaryValues.Check(
                                runs: [new TextRun(text: $"Summary {index}", isBold: false, link: null)],
                                label: null).Values.ShouldNotBeNull()));
        Guid id = await ResumeCalls.AddAsync(client: client, libraryId: accountId);
        Guid[] order = [.. items.AsEnumerable().Reverse()];

        LibraryAnswer ordered = await ResumeCalls.OrderItemsAsync(client: client, resumeId: id, itemIds: order);
        LibraryAnswer refused = await ResumeCalls.OrderItemsAsync(
                client: client,
                resumeId: id,
                itemIds: [.. items, Guid.NewGuid()]);

        string[] rows =
        [
            .. order.Select(selector: (item, index) => ResumeCalls.Row(itemId: item, position: index + 1)),
        ];
        ResumeCalls.ShouldHoldRows(answer: ordered, revision: 2, items: rows);
        refused.ShouldNameTheFields(expected: ["itemIds TooLong 200"]);
        ResumeCalls.ShouldHoldRows(
                answer: await ResumeCalls.GetAsync(client: client, resumeId: id),
                revision: 2,
                items: rows);
    }

    /// <summary>
    /// All sections in one sequence, with an own one in the second place, are stored and read back in it: the own
    /// section stands between two fixed ones, and no section gets a word about a tick.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task OrderSections_OwnOneInTheSecondPlace_StandsBetweenTwoFixedOnes()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        (LibraryFiller.Filled library, Guid id) = await ResumeCalls.SignInWithAnEmptyResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        List<JsonObject> places = WholeOrderOf(library: library);
        JsonObject own = places[^1];
        places.RemoveAt(index: places.Count - 1);
        places.Insert(index: 1, item: own);

        LibraryAnswer ordered = await OrderSectionsAsync(client: client, resumeId: id, places: places);

        string[] sequence = [.. places.Select(selector: NameOf)];
        sequence[1].ShouldBe(expected: library.CustomSectionIds[1].ToString());
        SequenceIn(answer: ordered).ShouldBe(expected: sequence);
        RevisionOf(answer: ordered).ShouldBe(expected: 2);
        SequenceIn(answer: await ResumeCalls.GetAsync(client: client, resumeId: id)).ShouldBe(expected: sequence);
        ResumeCalls.ShouldHoldRows(
                answer: ordered,
                revision: 2,
                ResumeCalls.Row(itemId: library.CustomSectionIds[1], position: 2),
                ResumeCalls.Row(itemId: library.CustomSectionIds[0], position: 9));
    }

    /// <summary>
    /// The greatest order there can be, 200 own sections and the seven fixed ones, goes through in one request. One
    /// place more answers 400 with the field and the bound, and the order from before stays.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task OrderSections_207And208Places_AreStoredAndRefusedWithTheBound()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        Guid[] own = await ResumeCalls.AddItemsAsync(
                factory: factory,
                accountId: accountId,
                count: 200,
                add: (library, seed, index) => library.Add(
                        seed: seed,
                        values: CustomSectionValues.Check(title: $"Section {index}").Values.ShouldNotBeNull()));
        Guid id = await ResumeCalls.AddAsync(client: client, libraryId: accountId);
        JsonObject[] places =
        [
            .. own.Take(count: 100).Select(selector: ResumeCalls.OwnPlace),
            .. ResumeCalls.FixedSections.Select(selector: ResumeCalls.FixedPlace),
            .. own.Skip(count: 100).Select(selector: ResumeCalls.OwnPlace),
        ];

        LibraryAnswer ordered = await OrderSectionsAsync(client: client, resumeId: id, places: places);
        LibraryAnswer refused = await OrderSectionsAsync(
                client: client,
                resumeId: id,
                places: [ResumeCalls.OwnPlace(itemId: Guid.NewGuid()), .. places]);

        string[] sequence = [.. places.Select(selector: NameOf)];
        sequence.Length.ShouldBe(expected: 207);
        SequenceIn(answer: ordered).ShouldBe(expected: sequence);
        refused.ShouldNameTheFields(expected: ["sections TooLong 207"]);
        SequenceIn(answer: await ResumeCalls.GetAsync(client: client, resumeId: id)).ShouldBe(expected: sequence);
    }

    /// <summary>
    /// An order that leaves out a section, a fixed one or an own one, answers 409 with the code <c>OrderChanged</c>,
    /// and the resume keeps every place it has.
    /// </summary>
    /// <param name="place">The place that is left out, from zero: the fixed sections come first.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public async Task OrderSections_OneLeftOut_Answers409AndStoresNothing(int place)
    {
        LibraryAnswer refused = await RefuseSectionsAsync(change: places => places.RemoveAt(index: place));

        refused.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "OrderChanged");
    }

    /// <summary>
    /// An order that names a section twice, a fixed one or an own one, answers 400 with the field <c>sections</c>, and
    /// the resume keeps every place it has.
    /// </summary>
    /// <param name="place">The place that comes again at the end, from zero: the fixed sections come first.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public async Task OrderSections_OneTwice_Answers400WithTheFieldAndStoresNothing(int place)
    {
        LibraryAnswer refused = await RefuseSectionsAsync(
                change: places => places.Add(item: places[place].DeepClone().AsObject()));

        refused.ShouldNameTheFields(expected: ["sections Invalid"]);
    }

    /// <summary>
    /// An entry that names a fixed section and an own one answers 400 with the field <c>sections</c>, and the resume
    /// keeps every place it has.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task OrderSections_NameAndIdInOneEntry_Answers400WithTheFieldAndStoresNothing()
    {
        LibraryAnswer refused = await RefuseSectionsAsync(change: places =>
        {
            places[^1]["section"] = NameOf(place: places[0]);
            places.RemoveAt(index: 0);
        });

        refused.ShouldNameTheFields(expected: ["sections Invalid"]);
    }

    /// <summary>
    /// A name that is no fixed section does not bind: it answers 400 without a code, also in another casing, and the
    /// resume keeps every place it has.
    /// </summary>
    /// <param name="name">The name in the place of a fixed section.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("Hobbies")]
    [InlineData("summaries")]
    [InlineData("Unknown")]
    public async Task OrderSections_NameThatIsNoSection_Answers400AndStoresNothing(string name)
    {
        LibraryAnswer refused = await RefuseSectionsAsync(
                change: places => places[0] = ResumeCalls.FixedPlace(section: name));

        refused.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest, customMessage: refused.Text);
        refused.Code.ShouldBeNull();
    }

    private const string Email = "ada.lovelace@example.test";

    /// <summary>The table of the routes that store an order of a resume, with one entry for each.</summary>
    private static readonly OrderRoute[] _routes =
    [
        new OrderRoute(
                pattern: ApiRoutes.ResumeItemsOrder,
                list: ApiRoutes.LibraryContacts,
                itemOf: library => library.ContactIds[0],
                newItemOf: NewContactOf,
                bodyOf: library => ResumeCalls.OrderBody(itemIds: [.. library.ContactIds.Reverse()])),
        new OrderRoute(
                pattern: ApiRoutes.ResumeSectionsOrder,
                list: ApiRoutes.LibraryCustomSections,
                itemOf: library => library.CustomSectionIds[0],
                newItemOf: libraryId => LibraryBodies.Add(
                        libraryId: libraryId,
                        values: LibraryBodies.CustomSection(title: "Night courses")),
                bodyOf: library => ResumeCalls.OrderSectionsBody(
                        places: [.. WholeOrderOf(library: library).AsEnumerable().Reverse()])),
    ];

    private static OrderRoute Find(string pattern)
    {
        return _routes.Single(predicate: route => string.Equals(
                a: route.Pattern,
                b: pattern,
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>Makes a client that shares its session with every other one of the same cookies.</summary>
    private static HttpClient TabOf(ResumeApiFactory factory, CookieContainer session)
    {
        return factory.CreateDefaultClient(handlers: new CookieContainerHandler(cookieContainer: session));
    }

    private static JsonObject NewContactOf(Guid libraryId)
    {
        return LibraryCalls.AddContactBody(libraryId: libraryId, type: "Email", value: "ada.later@example.test");
    }

    private static async Task<Guid> PostAsync(HttpClient client, string address, JsonObject body)
    {
        LibraryAnswer added = await LibraryCalls.SendAsync(
                client: client,
                method: HttpMethod.Post,
                address: address,
                body: body);
        added.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: added.Text);
        return added.Body["id"].ShouldNotBeNull().GetValue<Guid>();
    }

    /// <summary>Makes the places of all sections of a full library: the fixed ones and then the two own ones.</summary>
    private static List<JsonObject> WholeOrderOf(LibraryFiller.Filled library)
    {
        return
        [
            .. ResumeCalls.FixedSections.Select(selector: ResumeCalls.FixedPlace),
            .. library.CustomSectionIds.Select(selector: ResumeCalls.OwnPlace),
        ];
    }

    private static Task<LibraryAnswer> OrderSectionsAsync(
            HttpClient client,
            Guid resumeId,
            IEnumerable<JsonObject> places)
    {
        return ResumeCalls.OrderSectionsAsync(
                client: client,
                resumeId: resumeId,
                body: ResumeCalls.OrderSectionsBody(places:
                [
                    .. places.Select(selector: place => place.DeepClone().AsObject()),
                ]));
    }

    /// <summary>
    /// Sends the whole order of the sections with one change to a resume that has places already, expects the resume to
    /// be as before, and gives the answer.
    /// </summary>
    private static async Task<LibraryAnswer> RefuseSectionsAsync(Action<List<JsonObject>> change)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        ResumeFiller.Filled filled = await ResumeFiller.SignInWithAResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        LibraryAnswer before = await ResumeCalls.GetAsync(client: client, resumeId: filled.ResumeId);
        List<JsonObject> places = WholeOrderOf(library: filled.Library);
        change(places);

        LibraryAnswer refused = await OrderSectionsAsync(client: client, resumeId: filled.ResumeId, places: places);

        (await ResumeCalls.GetAsync(client: client, resumeId: filled.ResumeId)).Text.ShouldBe(expected: before.Text);
        return refused;
    }

    /// <summary>
    /// Gives the sections of a resume in the order of their places, the fixed ones and the own ones in one sequence.
    /// The places are the numbers from 1 on, without a gap.
    /// </summary>
    private static string[] SequenceIn(LibraryAnswer answer)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: answer.Text);
        JsonObject[] rows =
        [
            .. ((string[])["sections", "items"])
                    .SelectMany(selector: list => answer.Body[list].ShouldNotBeNull().AsArray())
                    .Select(selector: row => row.ShouldNotBeNull().AsObject())
                    .OrderBy(keySelector: PositionOf),
        ];
        rows.Select(selector: PositionOf).ShouldBe(expected: Enumerable.Range(start: 1, count: rows.Length));
        return [.. rows.Select(selector: NameOf)];
    }

    private static int PositionOf(JsonObject row)
    {
        return row["position"].ShouldNotBeNull().GetValue<int>();
    }

    private static string NameOf(JsonObject place)
    {
        return (place["section"] ?? place["itemId"]).Deserialize<string>().ShouldNotBeNull();
    }

    private static int RevisionOf(LibraryAnswer answer)
    {
        return answer.Body["revision"].ShouldNotBeNull().GetValue<int>();
    }

    /// <summary>One route that stores an order, with what the proofs for every order need.</summary>
    private sealed class OrderRoute
    {
        internal OrderRoute(
                string pattern,
                string list,
                Func<LibraryFiller.Filled, Guid> itemOf,
                Func<Guid, JsonObject> newItemOf,
                Func<LibraryFiller.Filled, JsonObject> bodyOf)
        {
            Pattern = pattern;
            List = list;
            ItemOf = itemOf;
            NewItemOf = newItemOf;
            _bodyOf = bodyOf;
        }

        /// <summary>Gets the pattern of the route.</summary>
        internal string Pattern { get; }

        /// <summary>Gets the address of the list of the library whose items the order names.</summary>
        internal string List { get; }

        /// <summary>Gets what finds an item that the order names.</summary>
        internal Func<LibraryFiller.Filled, Guid> ItemOf { get; }

        /// <summary>Gets what makes the body of one more item, from the id of the library.</summary>
        internal Func<Guid, JsonObject> NewItemOf { get; }

        /// <summary>Sends an order of the whole list of a full library, turned round.</summary>
        internal Task<LibraryAnswer> SendAsync(HttpClient client, Guid resumeId, LibraryFiller.Filled library)
        {
            return LibraryCalls.SendAsync(
                    client: client,
                    method: HttpMethod.Put,
                    address: Pattern.Replace(
                            oldValue: "{resumeId:guid}",
                            newValue: resumeId.ToString(),
                            comparisonType: StringComparison.Ordinal),
                    body: _bodyOf(library));
        }

        private readonly Func<LibraryFiller.Filled, JsonObject> _bodyOf;
    }
}
