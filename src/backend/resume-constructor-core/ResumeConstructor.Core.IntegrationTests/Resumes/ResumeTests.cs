using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Resumes;

/// <summary>
/// Proofs of the routes of the resumes: what a new resume answers, which names are kept and refused, the order of the
/// list, and that the library stays as it is. The isolation, the record and the limit of each route are proved by the
/// walks over every route.
/// </summary>
public sealed class ResumeTests
{
    /// <summary>Gets names that are kept, each with the form in which it is stored.</summary>
    public static TheoryData<string, string> KeptNames
    {
        get
        {
            return new()
            {
                { "  Workshop   lead ", "Workshop lead" },
                { "Jefe de taller & <b>C#</b>", "Jefe de taller & <b>C#</b>" },
                { $" {_longestName} ", _longestName },
            };
        }
    }

    /// <summary>Gets names that break a rule, each with its field error. Nothing stands for a missing name.</summary>
    public static TheoryData<string?, string> WrongNames
    {
        get
        {
            return new()
            {
                { null, "name Required" },
                { "  ", "name Required" },
                { "a\u0001", "name Invalid" },
                { $"{_longestName}b", "name TooLong 200" },
            };
        }
    }

    /// <summary>
    /// A new resume is answered whole: version 1, revision 1, the moment of the host, and no row. The list names it
    /// with the id of the library, and a read of it answers the same as its creation. The library is the same before
    /// and after.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostResume_LibraryAndName_AnswersTheWholeResumeAndLeavesTheLibrary()
    {
        await using var factory = new ResumeApiFactory(testServices: AddClock);
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled library = await LibraryFiller.SignInWithALibraryAsync(
                factory: factory,
                client: client,
                email: Email);
        LibraryAnswer before = await LibraryCalls.GetLibraryAsync(client: client);
        LibraryAnswer empty = await ResumeCalls.ListAsync(client: client);

        LibraryAnswer created = await ResumeCalls.CreateAsync(
                client: client,
                libraryId: library.LibraryId,
                name: "Workshop lead");

        created.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: created.Text);
        created.IsNoStore.ShouldBeTrue();
        Guid id = IdOf(answer: created);
        created.ShouldHoldJson(expected: $$"""
                {
                  "id": "{{id}}", "name": "Workshop lead", "version": 1, "createdAt": "{{Moment}}", "revision": 1,
                  "items": [], "sections": []
                }
                """);
        empty.ShouldHoldJson(expected: $$"""{"libraryId": "{{library.LibraryId}}", "resumes": []}""");
        LibraryAnswer list = await ResumeCalls.ListAsync(client: client);
        list.IsNoStore.ShouldBeTrue();
        list.ShouldHoldJson(expected: $$"""
                {
                  "libraryId": "{{library.LibraryId}}",
                  "resumes": [{"id": "{{id}}", "name": "Workshop lead", "version": 1, "createdAt": "{{Moment}}"}]
                }
                """);
        LibraryAnswer read = await ResumeCalls.GetAsync(client: client, resumeId: id);
        read.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        read.IsNoStore.ShouldBeTrue();
        read.Text.ShouldBe(expected: created.Text);
        (await LibraryCalls.GetLibraryAsync(client: client)).Text.ShouldBe(expected: before.Text);
    }

    /// <summary>
    /// A name is stored with its edges cut and is measured after that, as every text on one line: 200 characters are
    /// kept, also when a space stood on both sides of them.
    /// </summary>
    /// <param name="sent">The name that is sent.</param>
    /// <param name="kept">The name that is kept.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(KeptNames))]
    public async Task PostResume_AnyName_KeepsItWithItsEdgesCut(string sent, string kept)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        LibraryAnswer created = await ResumeCalls.CreateAsync(client: client, libraryId: libraryId, name: sent);

        created.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: created.Text);
        NameOf(answer: created).ShouldBe(expected: kept);
        NamesIn(list: await ResumeCalls.ListAsync(client: client)).ShouldBe(expected: [kept]);
    }

    /// <summary>
    /// A missing name, a blank one, one with a control sign and one that is too long answer 400 with the field and, for
    /// the last one, its bound. Nothing is stored.
    /// </summary>
    /// <param name="name">The name; nothing leaves it out of the body.</param>
    /// <param name="expected">The field error.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(WrongNames))]
    public async Task PostResume_WrongName_Answers400WithTheField(string? name, string expected)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        LibraryAnswer refused = await ResumeCalls.CreateAsync(client: client, libraryId: libraryId, name: name);

        refused.ShouldNameTheFields(expected: [expected]);
        refused.IsNoStore.ShouldBeTrue();
        NamesIn(list: await ResumeCalls.ListAsync(client: client)).ShouldBeEmpty();
    }

    /// <summary>Two resumes with one name are two resumes: both are made, and each is read under its own id.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostResume_TheSameNameTwice_MakesTwoResumes()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        Guid first = await CreatedAsync(client: client, libraryId: libraryId, name: "Workshop lead");
        Guid second = await CreatedAsync(client: client, libraryId: libraryId, name: "Workshop lead");

        first.ShouldNotBe(expected: second);
        NamesIn(list: await ResumeCalls.ListAsync(client: client)).ShouldBe(
                expected: ["Workshop lead", "Workshop lead"]);
        IdOf(answer: await ResumeCalls.GetAsync(client: client, resumeId: first)).ShouldBe(expected: first);
        IdOf(answer: await ResumeCalls.GetAsync(client: client, resumeId: second)).ShouldBe(expected: second);
    }

    /// <summary>
    /// A call without a session answers 401, and one without the request header is refused before the route. Neither
    /// makes a resume.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostResume_WithoutASessionOrTheRequestHeader_IsRefused()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpClient anonymous = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        LibraryAnswer withoutASession = await ResumeCalls.CreateAsync(
                client: anonymous,
                libraryId: libraryId,
                name: "Workshop lead");
        client.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();
        LibraryAnswer withoutTheHeader = await ResumeCalls.CreateAsync(
                client: client,
                libraryId: libraryId,
                name: "Workshop lead");

        withoutASession.ShouldRefuse(statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
        withoutTheHeader.ShouldRefuse(statusCode: HttpStatusCode.BadRequest, code: "RequestHeaderMissing");
        NamesIn(list: await ResumeCalls.ListAsync(client: client)).ShouldBeEmpty();
    }

    /// <summary>
    /// Each of two users sees its own resume only, in the list and by its id. The answer for the resume of the other
    /// one is the answer for an id that was never given.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetResume_OfAnotherUser_AnswersAsForAnUnknownId()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpClient other = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        Guid otherId = await LibraryCalls.SignInNewAsync(factory: factory, client: other, email: OtherEmail);
        Guid own = await CreatedAsync(client: client, libraryId: libraryId, name: "Workshop lead");
        Guid foreign = await CreatedAsync(client: other, libraryId: otherId, name: "Harbour pilot");

        LibraryAnswer ofTheOther = await ResumeCalls.GetAsync(client: client, resumeId: foreign);
        LibraryAnswer ofNobody = await ResumeCalls.GetAsync(client: client, resumeId: Guid.NewGuid());

        ofTheOther.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        ofTheOther.WithoutTheTraceId().ShouldBe(expected: ofNobody.WithoutTheTraceId());
        IdsIn(list: await ResumeCalls.ListAsync(client: client)).ShouldBe(expected: [own]);
        IdsIn(list: await ResumeCalls.ListAsync(client: other)).ShouldBe(expected: [foreign]);
    }

    /// <summary>
    /// The list has the newest resume first. Of two that were made at one moment the one with the greater id stands
    /// first, so the order is the same at every read.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetResumes_TwoOfOneMomentAndANewerOne_HasTheNewestFirstAndThenTheGreaterId()
    {
        var clock = new TestClock(now: _now, timersRun: false);
        await using var factory = new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        Guid first = await CreatedAsync(client: client, libraryId: libraryId, name: "First");
        Guid second = await CreatedAsync(client: client, libraryId: libraryId, name: "Second");
        clock.Advance(by: TimeSpan.FromSeconds(seconds: 1));
        Guid newest = await CreatedAsync(client: client, libraryId: libraryId, name: "Newest");

        Guid[] once = IdsIn(list: await ResumeCalls.ListAsync(client: client));
        Guid[] again = IdsIn(list: await ResumeCalls.ListAsync(client: client));

        Guid[] ofOneMoment = first.CompareTo(value: second) > 0 ? [first, second] : [second, first];
        once.ShouldBe(expected: [newest, .. ofOneMoment]);
        again.ShouldBe(expected: once);
    }

    /// <summary>
    /// A deletion with the seen version answers 204 without a body. The list lacks the resume from then on and keeps
    /// the other one, a read and a second deletion answer 404, and the library is the same before and after.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DeleteResume_SeenVersion_EndsTheResumeAndLeavesTheLibrary()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        ResumeFiller.Filled filled = await ResumeFiller.SignInWithAResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        Guid kept = await CreatedAsync(client: client, libraryId: filled.Library.LibraryId, name: "Kept");
        LibraryAnswer before = await LibraryCalls.GetLibraryAsync(client: client);

        LibraryAnswer deleted = await ResumeCalls.DeleteAsync(client: client, resumeId: filled.ResumeId, version: 1);

        deleted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: deleted.Text);
        deleted.IsNoStore.ShouldBeTrue();
        deleted.Text.ShouldBeEmpty();
        IdsIn(list: await ResumeCalls.ListAsync(client: client)).ShouldBe(expected: [kept]);
        (await ResumeCalls.GetAsync(client: client, resumeId: filled.ResumeId))
                .ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        (await ResumeCalls.DeleteAsync(client: client, resumeId: filled.ResumeId, version: 1))
                .ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        (await LibraryCalls.GetLibraryAsync(client: client)).Text.ShouldBe(expected: before.Text);
    }

    /// <summary>
    /// A rename with the seen version answers the whole resume with the new name and the next version. The list
    /// follows, and the library is the same before and after. A rename to the name the resume has raises no version.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutResume_NewNameAndThenTheSame_RaisesTheVersionOnce()
    {
        await using var factory = new ResumeApiFactory(testServices: AddClock);
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled library = await LibraryFiller.SignInWithALibraryAsync(
                factory: factory,
                client: client,
                email: Email);
        LibraryAnswer before = await LibraryCalls.GetLibraryAsync(client: client);
        Guid id = await CreatedAsync(client: client, libraryId: library.LibraryId, name: "Workshop lead");

        LibraryAnswer renamed = await ResumeCalls.RenameAsync(
                client: client,
                resumeId: id,
                version: 1,
                name: " Night shift lead ");
        LibraryAnswer again = await ResumeCalls.RenameAsync(
                client: client,
                resumeId: id,
                version: 2,
                name: "Night shift lead");

        renamed.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: renamed.Text);
        renamed.ShouldHoldJson(expected: $$"""
                {
                  "id": "{{id}}", "name": "Night shift lead", "version": 2, "createdAt": "{{Moment}}", "revision": 2,
                  "items": [], "sections": []
                }
                """);
        again.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: again.Text);
        again.Text.ShouldBe(expected: renamed.Text);
        NamesIn(list: await ResumeCalls.ListAsync(client: client)).ShouldBe(expected: ["Night shift lead"]);
        (await LibraryCalls.GetLibraryAsync(client: client)).Text.ShouldBe(expected: before.Text);
    }

    /// <summary>
    /// A rename and a deletion with an older version answer 409 with the code <c>ItemChanged</c>, and the resume stays
    /// as the change before left it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ChangeOfAResume_OlderVersion_Answers409AndChangesNothing()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        Guid id = await CreatedAsync(client: client, libraryId: libraryId, name: "Workshop lead");
        LibraryAnswer stored = await ResumeCalls.RenameAsync(
                client: client,
                resumeId: id,
                version: 1,
                name: "Night shift lead");

        LibraryAnswer rename = await ResumeCalls.RenameAsync(
                client: client,
                resumeId: id,
                version: 1,
                name: "Harbour pilot");
        LibraryAnswer deletion = await ResumeCalls.DeleteAsync(client: client, resumeId: id, version: 1);

        rename.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ItemChanged");
        deletion.ShouldRefuse(statusCode: HttpStatusCode.Conflict, code: "ItemChanged");
        (await ResumeCalls.GetAsync(client: client, resumeId: id)).Text.ShouldBe(expected: stored.Text);
    }

    /// <summary>A wrong name of a rename answers 400 with the field, as the name of a new resume does.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutResume_BlankName_Answers400WithTheField()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);
        Guid id = await CreatedAsync(client: client, libraryId: libraryId, name: "Workshop lead");

        LibraryAnswer refused = await ResumeCalls.RenameAsync(client: client, resumeId: id, version: 1, name: " ");

        refused.ShouldNameTheFields(expected: ["name Required"]);
        NamesIn(list: await ResumeCalls.ListAsync(client: client)).ShouldBe(expected: ["Workshop lead"]);
    }

    /// <summary>
    /// Ticks and orders answer the whole resume with every row it has by then and a higher revision. They raise no
    /// version, so a rename that began before them is not refused. What a row does not say is left out of it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task TicksAndOrders_OneAfterAnother_AnswerTheWholeResumeAndRaiseNoVersion()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled library = await LibraryFiller.SignInWithALibraryAsync(
                factory: factory,
                client: client,
                email: Email);
        Guid id = await CreatedAsync(client: client, libraryId: library.LibraryId, name: "Workshop lead");
        (Guid job, Guid secondJob) = (library.JobIds[0], library.JobIds[1]);
        Guid contact = library.ContactIds[0];

        LibraryAnswer ticked = await ResumeCalls.ShowAsync(client: client, resumeId: id, isShown: true, job);
        LibraryAnswer leftOut = await ResumeCalls.ShowAsync(client: client, resumeId: id, isShown: false, contact);
        LibraryAnswer ordered = await ResumeCalls.OrderItemsAsync(client: client, resumeId: id, secondJob, job);
        LibraryAnswer renamed = await ResumeCalls.RenameAsync(
                client: client,
                resumeId: id,
                version: 1,
                name: "Night shift lead");

        ShouldHoldRows(answer: ticked, revision: 2, items: [Shown(itemId: job)]);
        ShouldHoldRows(
                answer: leftOut,
                revision: 3,
                items: [Shown(itemId: job), $$"""{"itemId":"{{contact}}","isShown":false}"""]);
        string[] rows =
        [
            $$"""{"itemId":"{{job}}","isShown":true,"position":2}""",
            $$"""{"itemId":"{{contact}}","isShown":false}""",
            $$"""{"itemId":"{{secondJob}}","position":1}""",
        ];
        ShouldHoldRows(answer: ordered, revision: 4, items: rows);
        ordered.Body["version"].ShouldNotBeNull().GetValue<int>().ShouldBe(expected: 1);
        ShouldHoldRows(answer: renamed, revision: 5, items: rows);
        renamed.Body["version"].ShouldNotBeNull().GetValue<int>().ShouldBe(expected: 2);
        (await ResumeCalls.GetAsync(client: client, resumeId: id)).Text.ShouldBe(expected: renamed.Text);
    }

    /// <summary>
    /// An order of the sections is stored as it was sent: every place gets its number, those of the fixed sections and
    /// those of the custom ones, and no place says anything about a tick.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task OrderSections_FixedAndOwnSections_KeepsTheOrderAsItWasSent()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        LibraryFiller.Filled library = await LibraryFiller.SignInWithALibraryAsync(
                factory: factory,
                client: client,
                email: Email);
        Guid id = await CreatedAsync(client: client, libraryId: library.LibraryId, name: "Workshop lead");
        (Guid own, Guid secondOwn) = (library.CustomSectionIds[0], library.CustomSectionIds[1]);

        LibraryAnswer ordered = await ResumeCalls.OrderSectionsAsync(
                client: client,
                resumeId: id,
                body: ResumeCalls.OrderSectionsBody(places:
                [
                    ResumeCalls.OwnPlace(itemId: secondOwn),
                    .. ResumeCalls.FixedSections.Reverse().Select(selector: ResumeCalls.FixedPlace),
                    ResumeCalls.OwnPlace(itemId: own),
                ]));

        ShouldHoldRows(
                answer: ordered,
                revision: 2,
                items: [$$"""{"itemId":"{{secondOwn}}","position":1}""", $$"""{"itemId":"{{own}}","position":9}"""]);
        ordered.Body["sections"].ShouldNotBeNull().AsArray()
                .Select(selector: row => row.ShouldNotBeNull().ToJsonString())
                .ShouldBe(
                        expected: ResumeCalls.FixedSections.Reverse().Select(selector: (name, index) =>
                                new JsonObject { ["section"] = name, ["position"] = index + 2 }.ToJsonString()),
                        ignoreOrder: true);
    }

    /// <summary>
    /// A place that is nothing, that names no section or that names two of them is refused with a field error on
    /// <c>sections</c>, and so is an order without a place. It is not left out of the order, and nothing is stored.
    /// </summary>
    /// <param name="places">The places, with <c>{own}</c> for the id of a custom section.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("")]
    [InlineData("""{"section":"Skills"},null""")]
    [InlineData("""{"section":"Skills"},{}""")]
    [InlineData("""{"section":"Skills","itemId":"{own}"}""")]
    [InlineData("""{"section":"Skills"},{"section":"Skills"}""")]
    public async Task OrderSections_WrongPlace_Answers400WithTheField(string places)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        ResumeFiller.Filled filled = await ResumeFiller.SignInWithAResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        LibraryAnswer before = await ResumeCalls.GetAsync(client: client, resumeId: filled.ResumeId);
        string body = $$"""{"sections":[{{places}}]}""".Replace(
                oldValue: "{own}",
                newValue: filled.OwnSectionId.ToString(),
                comparisonType: StringComparison.Ordinal);

        LibraryAnswer refused = await ResumeCalls.OrderSectionsAsync(
                client: client,
                resumeId: filled.ResumeId,
                body: JsonNode.Parse(json: body).ShouldNotBeNull().AsObject());

        refused.ShouldNameTheFields(expected: ["sections Invalid"]);
        (await ResumeCalls.GetAsync(client: client, resumeId: filled.ResumeId)).Text.ShouldBe(expected: before.Text);
    }

    /// <summary>
    /// A custom section of another user in the order of the sections, at its first or at its second place, answers the
    /// same as an id that was never given, and nothing is stored.
    /// </summary>
    /// <param name="place">The place of the foreign section, from zero.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task OrderSections_OwnSectionOfAnotherUser_AnswersAsForAnUnknownId(int place)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        using HttpClient other = factory.CreateClient();
        ResumeFiller.Filled filled = await ResumeFiller.SignInWithAResumeAsync(
                factory: factory,
                client: client,
                email: Email);
        ResumeFiller.Filled foreign = await ResumeFiller.SignInWithAResumeAsync(
                factory: factory,
                client: other,
                email: OtherEmail);
        LibraryAnswer before = await ResumeCalls.GetAsync(client: client, resumeId: filled.ResumeId);

        LibraryAnswer ofTheOther = await OrderWithAsync(
                client: client,
                filled: filled,
                place: place,
                itemId: foreign.OwnSectionId);
        LibraryAnswer ofNobody = await OrderWithAsync(
                client: client,
                filled: filled,
                place: place,
                itemId: Guid.NewGuid());

        ofTheOther.ShouldRefuse(statusCode: HttpStatusCode.NotFound, code: "NotFound");
        ofTheOther.WithoutTheTraceId().ShouldBe(expected: ofNobody.WithoutTheTraceId());
        (await ResumeCalls.GetAsync(client: client, resumeId: filled.ResumeId)).Text.ShouldBe(expected: before.Text);
    }

    /// <summary>
    /// No name of a resume reaches a log, whether it is stored or refused, on a host that writes every level. The line
    /// of a request names the resume by its id.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ResumeFlow_EveryLevel_LogsNoName()
    {
        using var logs = new EveryLogEntry();
        await using var shared = new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: logs));
        await using WebApplicationFactory<Program> factory = shared.WithWebHostBuilder(configuration: builder =>
        {
            foreach (string category in _categories)
            {
                builder.UseSetting(key: $"Logging:LogLevel:{category}", value: "Trace");
            }
        });
        using HttpClient client = factory.CreateClient();
        Guid libraryId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: Email);

        Guid id = await CreatedAsync(client: client, libraryId: libraryId, name: _names[0]);
        HttpStatusCode[] answers =
        [
            (await ResumeCalls.RenameAsync(client: client, resumeId: id, version: 1, name: _names[1])).StatusCode,
            (await ResumeCalls.RenameAsync(client: client, resumeId: id, version: 1, name: _names[2])).StatusCode,
            (await ResumeCalls.RenameAsync(client: client, resumeId: id, version: 2, name: _names[3])).StatusCode,
            (await ResumeCalls.ListAsync(client: client)).StatusCode,
            (await ResumeCalls.GetAsync(client: client, resumeId: id)).StatusCode,
            (await ResumeCalls.DeleteAsync(client: client, resumeId: id, version: 2)).StatusCode,
        ];

        answers.ShouldBe(expected:
        [
            HttpStatusCode.OK,
            HttpStatusCode.Conflict,
            HttpStatusCode.BadRequest,
            HttpStatusCode.OK,
            HttpStatusCode.OK,
            HttpStatusCode.NoContent,
        ]);
        logs.Entries.Where(predicate: entry => entry.Text.Contains(
                value: id.ToString(),
                comparisonType: StringComparison.Ordinal)).ShouldNotBeEmpty();
        EveryLogEntry.ShouldHoldNone(
                entries: logs.Entries,
                secrets:
                [
                    .. _names.Select(selector: (name, index) => new LoggedSecret(
                            name: $"name {index}",
                            value: name,
                            ignoresCase: true)),
                ]);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";
    private const string Moment = "2027-01-02T09:30:00+00:00";

    private static readonly string _longestName = new(c: 'b', count: 200);

    /// <summary>The categories whose level the settings of the host name, and the one for all others.</summary>
    private static readonly string[] _categories =
    [
        "Default",
        "Microsoft.AspNetCore.Hosting.Diagnostics",
        "Microsoft.AspNetCore.Routing",
    ];

    /// <summary>A stored name, the name after it, one of an older version and one that is too long.</summary>
    private static readonly string[] _names =
    [
        "Quartz foundry lead",
        "Saffron harbour pilot",
        "Juniper bridge painter",
        new(c: 'q', count: 201),
    ];

    private static readonly DateTimeOffset _now = new(
            year: 2027,
            month: 1,
            day: 2,
            hour: 9,
            minute: 30,
            second: 0,
            offset: TimeSpan.Zero);

    private static string Shown(Guid itemId)
    {
        return $$"""{"itemId":"{{itemId}}","isShown":true}""";
    }

    private static void ShouldHoldRows(LibraryAnswer answer, int revision, string[] items)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: answer.Text);
        answer.Body["revision"].ShouldNotBeNull().GetValue<int>().ShouldBe(expected: revision);
        answer.Body["items"].ShouldNotBeNull().AsArray()
                .Select(selector: row => row.ShouldNotBeNull().ToJsonString())
                .ShouldBe(expected: items, ignoreOrder: true);
    }

    private static Task<LibraryAnswer> OrderWithAsync(
            HttpClient client,
            ResumeFiller.Filled filled,
            int place,
            Guid itemId)
    {
        Guid[] own = [.. filled.Library.CustomSectionIds];
        own[place] = itemId;
        return ResumeCalls.OrderSectionsAsync(
                client: client,
                resumeId: filled.ResumeId,
                body: ResumeCalls.OrderSectionsBody(places:
                [
                    .. own.Select(selector: ResumeCalls.OwnPlace),
                    .. ResumeCalls.FixedSections.Select(selector: ResumeCalls.FixedPlace),
                ]));
    }

    private static void AddClock(IServiceCollection services)
    {
        services.AddSingleton<TimeProvider>(implementationInstance: new TestClock(now: _now, timersRun: false));
    }

    private static async Task<Guid> CreatedAsync(HttpClient client, Guid libraryId, string name)
    {
        LibraryAnswer created = await ResumeCalls.CreateAsync(client: client, libraryId: libraryId, name: name);
        created.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: created.Text);
        return IdOf(answer: created);
    }

    private static Guid IdOf(LibraryAnswer answer)
    {
        return answer.Body["id"].ShouldNotBeNull().GetValue<Guid>();
    }

    private static string NameOf(LibraryAnswer answer)
    {
        return answer.Body["name"].ShouldNotBeNull().GetValue<string>();
    }

    private static Guid[] IdsIn(LibraryAnswer list)
    {
        return [.. ResumesIn(list: list).Select(selector: resume => resume["id"].ShouldNotBeNull().GetValue<Guid>())];
    }

    private static string[] NamesIn(LibraryAnswer list)
    {
        return
        [
            .. ResumesIn(list: list).Select(selector: resume => resume["name"].ShouldNotBeNull().GetValue<string>()),
        ];
    }

    private static JsonObject[] ResumesIn(LibraryAnswer list)
    {
        list.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: list.Text);
        return
        [
            .. list.Body["resumes"].ShouldNotBeNull().AsArray()
                    .Select(selector: resume => resume.ShouldNotBeNull().AsObject()),
        ];
    }
}
