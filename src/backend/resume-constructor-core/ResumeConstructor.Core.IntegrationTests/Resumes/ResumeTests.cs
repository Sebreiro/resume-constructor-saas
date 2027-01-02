using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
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

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";
    private const string Moment = "2027-01-02T09:30:00+00:00";

    private static readonly string _longestName = new(c: 'b', count: 200);

    private static readonly DateTimeOffset _now = new(
            year: 2027,
            month: 1,
            day: 2,
            hour: 9,
            minute: 30,
            second: 0,
            offset: TimeSpan.Zero);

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
