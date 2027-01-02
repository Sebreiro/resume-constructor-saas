using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Mime;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Protection;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Protection;

/// <summary>
/// Proofs of the limit of content changes, on the route that saves the profile. It counts the changes of one account,
/// whichever client sends them, and never counts them for another account. A change over the limit answers 429 as
/// every other limit does and stores nothing, and the read has no limit. A host whose permit limit or window is not
/// positive does not start, so the limit cannot be switched off by a wrong number. That every other changing route has
/// the limit too is proved by a walk over <see cref="RouteSamples"/>. What only another route can show is proved on one
/// that exists only in the tests. Every call of a test host comes from no client address, so all accounts of a test
/// share one.
/// </summary>
public sealed class ContentChangeLimitTests
{
    /// <summary>
    /// A host whose permit limit of content changes is zero does not start, and the one failure it reports names
    /// that setting.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_ContentChangePermitZero_FailsAndNamesTheSetting()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: PermitLimitKey,
                value: "0");

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Failures.ShouldHaveSingleItem().ShouldContain(
                expected: PermitLimitKey,
                caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// A host whose window of content changes is zero does not start, and the one failure it reports names that
    /// setting.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_ContentChangeWindowZero_FailsAndNamesTheSetting()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: WindowKey,
                value: "00:00:00");

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Failures.ShouldHaveSingleItem().ShouldContain(
                expected: WindowKey,
                caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// On a host whose limit is two changes, the third save of a profile answers 429 as
    /// <c>application/problem+json</c> with the code <c>RateLimited</c> and a <c>Retry-After</c> header in whole
    /// seconds, greater than zero and not above the window. No cache may keep that answer either.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutProfile_OverTheLimit_Answers429WithTheCodeAndRetryAfter()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithPermits(shared: shared, permits: "2");
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: FirstEmail);

        HttpStatusCode first = await SaveAsync(client: client, accountId: accountId);
        HttpStatusCode second = await SaveAsync(client: client, accountId: accountId, version: 1);
        LibraryAnswer third = await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: accountId, version: 1));

        first.ShouldBe(expected: HttpStatusCode.OK);
        second.ShouldBe(expected: HttpStatusCode.OK);
        third.ShouldRefuse(statusCode: HttpStatusCode.TooManyRequests, code: "RateLimited");
        third.IsNoStore.ShouldBeTrue();
        string retryAfter = third.Headers
                .Where(predicate: header => header.StartsWith(
                        value: RetryAfterHeader,
                        comparisonType: StringComparison.Ordinal))
                .ShouldHaveSingleItem();
        int.Parse(
                s: retryAfter[RetryAfterHeader.Length..],
                style: NumberStyles.None,
                provider: CultureInfo.InvariantCulture).ShouldBeInRange(from: 1, to: DefaultWindowSeconds);
    }

    /// <summary>
    /// A save over the limit stores and records nothing: the profile, the revision of the library and the changes are
    /// as they were after the last save that was allowed.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutProfile_OverTheLimit_StoresAndRecordsNothing()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithPermits(shared: shared, permits: "2");
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: FirstEmail);
        await SaveAsync(client: client, accountId: accountId);
        await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: accountId, fullName: "Ada Second", version: 1));
        IReadOnlyList<string> before = await StoredLibraryRows.ReadAsync(factory: factory, accountId: accountId);

        LibraryAnswer refused = await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: accountId, fullName: "Ada Third", version: 2));

        refused.StatusCode.ShouldBe(expected: HttpStatusCode.TooManyRequests);
        StoredLibraryRows.CountOf(rows: before, table: "change_set").ShouldBe(expected: 2);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: accountId)).ShouldBe(expected: before);
    }

    /// <summary>
    /// On a host whose limit is one change, an account that used up its number is refused, and the first change of
    /// another account from the same address passes.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutProfile_TwoAccountsFromOneAddress_CountApart()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithPermits(shared: shared, permits: "1");
        using HttpClient client = factory.CreateClient();
        using HttpClient other = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: FirstEmail);
        Guid otherId = await LibraryCalls.SignInNewAsync(factory: factory, client: other, email: OtherEmail);

        HttpStatusCode first = await SaveAsync(client: client, accountId: accountId);
        HttpStatusCode overTheLimit = await SaveAsync(client: client, accountId: accountId, version: 1);
        HttpStatusCode ofTheOther = await SaveAsync(client: other, accountId: otherId);

        first.ShouldBe(expected: HttpStatusCode.OK);
        overTheLimit.ShouldBe(expected: HttpStatusCode.TooManyRequests);
        ofTheOther.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>Two clients that are signed in to one account use up one number together.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutProfile_OneAccountFromTwoClients_CountsTogether()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithPermits(shared: shared, permits: "2");
        using HttpClient client = factory.CreateClient();
        using HttpClient second = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: FirstEmail);
        await TestAccounts.SignInAsync(client: second, email: FirstEmail);

        HttpStatusCode ofTheFirst = await SaveAsync(client: client, accountId: accountId);
        HttpStatusCode ofTheSecond = await SaveAsync(client: second, accountId: accountId, version: 1);
        HttpStatusCode overTheLimit = await SaveAsync(client: client, accountId: accountId, version: 1);

        ofTheFirst.ShouldBe(expected: HttpStatusCode.OK);
        ofTheSecond.ShouldBe(expected: HttpStatusCode.OK);
        overTheLimit.ShouldBe(expected: HttpStatusCode.TooManyRequests);
    }

    /// <summary>
    /// The read has no limit: an account that used up its number reads its library again and again, and the reads
    /// before that took no permit.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetLibrary_ManyCallsOverTheLimit_IsNeverLimited()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithPermits(shared: shared, permits: "1");
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: FirstEmail);

        HttpStatusCode[] before = await ReadThreeTimesAsync(client: client);
        await ShouldHaveOneChangeLeftAsync(client: client, accountId: accountId);
        HttpStatusCode[] after = await ReadThreeTimesAsync(client: client);

        before.ShouldAllBe(elementPredicate: status => status == HttpStatusCode.OK);
        after.ShouldAllBe(elementPredicate: status => status == HttpStatusCode.OK);
    }

    /// <summary>
    /// A call without a session is answered 401, however often it comes, and takes no permit of the account it names
    /// in its body.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutProfile_WithoutASession_Answers401AndTakesNoPermit()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithPermits(shared: shared, permits: "1");
        using HttpClient client = factory.CreateClient();
        using HttpClient anonymous = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: FirstEmail);

        HttpStatusCode first = await SaveAsync(client: anonymous, accountId: accountId);
        HttpStatusCode second = await SaveAsync(client: anonymous, accountId: accountId);

        first.ShouldBe(expected: HttpStatusCode.Unauthorized);
        second.ShouldBe(expected: HttpStatusCode.Unauthorized);
        await ShouldHaveOneChangeLeftAsync(client: client, accountId: accountId);
    }

    /// <summary>A request without the request header is answered 400 and takes no permit.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutProfile_WithoutTheRequestHeader_TakesNoPermit()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithPermits(shared: shared, permits: "1");
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: FirstEmail);
        client.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();

        HttpStatusCode refused = await SaveAsync(client: client, accountId: accountId);

        refused.ShouldBe(expected: HttpStatusCode.BadRequest);
        client.DefaultRequestHeaders.Add(name: ApiHeaders.Request, value: ApiHeaders.RequestValue);
        await ShouldHaveOneChangeLeftAsync(client: client, accountId: accountId);
    }

    /// <summary>
    /// A body that cannot be read as the JSON of the route takes no permit: on a host whose limit is one change,
    /// the account still has its one change after it, and only that one.
    /// </summary>
    /// <param name="body">The text of the body.</param>
    /// <param name="mediaType">The media type the request names.</param>
    /// <param name="expected">The status of the answer.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("{", MediaTypeNames.Application.Json, HttpStatusCode.BadRequest)]
    [InlineData("{\"libraryId\":1}", MediaTypeNames.Application.Json, HttpStatusCode.BadRequest)]
    [InlineData("fullName=Ada", MediaTypeNames.Application.FormUrlEncoded, HttpStatusCode.UnsupportedMediaType)]
    public async Task PutProfile_BodyThatCannotBeRead_TakesNoPermit(
            string body,
            string mediaType,
            HttpStatusCode expected)
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithPermits(shared: shared, permits: "1");
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: FirstEmail);
        using var content = new StringContent(content: body, encoding: Encoding.UTF8, mediaType: mediaType);

        LibraryAnswer refused = await LibraryCalls.PutProfileAsync(client: client, content: content);

        refused.StatusCode.ShouldBe(expected: expected);
        await ShouldHaveOneChangeLeftAsync(client: client, accountId: accountId);
    }

    /// <summary>
    /// A request that reaches the limit takes a permit also when it is refused after that: an empty body, the JSON
    /// value <c>null</c>, a name that breaks a rule, the library of another account and a version that is not the
    /// stored one. On a host whose limit is one change, the account has no change left after it.
    /// </summary>
    /// <param name="body">The text of the body, with a place for the library id.</param>
    /// <param name="expected">The status of the answer.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("", HttpStatusCode.BadRequest)]
    [InlineData("null", HttpStatusCode.BadRequest)]
    [InlineData("{\"libraryId\":\"{id}\",\"fullName\":\" \"}", HttpStatusCode.BadRequest)]
    [InlineData("{\"libraryId\":\"" + OtherLibrary + "\",\"fullName\":\"Ada\"}", HttpStatusCode.NotFound)]
    [InlineData("{\"libraryId\":\"{id}\",\"fullName\":\"Ada\",\"version\":7}", HttpStatusCode.Conflict)]
    public async Task PutProfile_RefusedAfterTheLimit_TakesThePermit(string body, HttpStatusCode expected)
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithPermits(shared: shared, permits: "1");
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: FirstEmail);
        using var content = new StringContent(
                content: body.Replace(
                        oldValue: "{id}",
                        newValue: accountId.ToString(),
                        comparisonType: StringComparison.Ordinal),
                encoding: Encoding.UTF8,
                mediaType: MediaTypeNames.Application.Json);

        LibraryAnswer refused = await LibraryCalls.PutProfileAsync(client: client, content: content);
        HttpStatusCode next = await SaveAsync(client: client, accountId: accountId);

        refused.StatusCode.ShouldBe(expected: expected);
        next.ShouldBe(expected: HttpStatusCode.TooManyRequests);
    }

    /// <summary>
    /// A session that names no account passes the limit, which has nobody to count it for, and the endpoint answers it
    /// 401 and ends it. That stays so after more calls than the limit allows: such calls are never counted together.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutProfile_SessionNamesNoAccount_Answers401AndEndsTheSessionEveryTime()
    {
        await using var shared = new ResumeApiFactory(testServices: SessionWithoutAccount.AddTo);
        await using WebApplicationFactory<Program> factory = WithPermits(shared: shared, permits: "1");
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: FirstEmail);

        for (int call = 0; call < 3; call++)
        {
            LibraryAnswer answer = await LibraryCalls.PutProfileAsync(
                    client: client,
                    body: LibraryCalls.ProfileBody(libraryId: accountId));

            answer.ShouldRefuse(statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
            answer.EndsTheSession.ShouldBeTrue();
            await TestAccounts.SignInAsync(client: client, email: FirstEmail);
        }

        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: accountId)).ShouldBeEmpty();
    }

    /// <summary>
    /// On a host whose limit is one change, an account saves its profile once, and then every changing route of the
    /// library and of the resumes, called with the ids of that account, answers 429 with the code <c>RateLimited</c>,
    /// which no cache may keep, and changes nothing. So every route has the limit, and all of them share the one count.
    /// The routes are those of <see cref="RouteSamples"/>, where a changing route without a row fails.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task EveryChangingRoute_AccountIsOverItsLimit_Answers429AndChangesNothing()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithPermits(shared: shared, permits: "1");
        using HttpClient client = factory.CreateClient();
        ResumeFiller.Filled filled = await ResumeFiller.SignInWithAResumeAsync(
                factory: factory,
                client: client,
                email: FirstEmail);
        Guid accountId = filled.Library.LibraryId;
        RouteSample[] samples = [.. RouteSamples.All.Where(predicate: sample => sample.Action is not null)];
        HttpStatusCode last = await SaveAsync(client: client, accountId: accountId, version: 1);
        IReadOnlyList<string> before = await StoredLibraryRows.ReadAsync(factory: factory, accountId: accountId);

        last.ShouldBe(expected: HttpStatusCode.OK);
        samples.ShouldNotBeEmpty();
        foreach (RouteSample sample in samples)
        {
            LibraryAnswer answer = await sample.SendAsync(client: client, ids: RouteSamples.IdsOf(resume: filled));

            answer.StatusCode.ShouldBe(
                    expected: HttpStatusCode.TooManyRequests,
                    customMessage: sample.ToString());
            answer.ShouldRefuse(statusCode: HttpStatusCode.TooManyRequests, code: "RateLimited");
            answer.IsNoStore.ShouldBeTrue(customMessage: sample.ToString());
        }

        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: accountId)).ShouldBe(expected: before);
    }

    /// <summary>
    /// A change of the library and changes of a resume use up one number of an account. On a host whose limit is three
    /// changes, the three allowed ones pass, and the next change of a resume and the next one of the library are both
    /// refused and store nothing. Another account still has its changes.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task LimitedRoutes_ChangesOfTheLibraryAndOfAResume_ShareOneCount()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithPermits(shared: shared, permits: "3");
        using HttpClient client = factory.CreateClient();
        using HttpClient other = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: FirstEmail);
        Guid otherId = await LibraryCalls.SignInNewAsync(factory: factory, client: other, email: OtherEmail);

        LibraryAnswer created = await ResumeCalls.CreateAsync(client: client, libraryId: accountId, name: "First");
        Guid resumeId = created.Body["id"].ShouldNotBeNull().GetValue<Guid>();
        HttpStatusCode saved = await SaveAsync(client: client, accountId: accountId);
        LibraryAnswer renamed = await ResumeCalls.RenameAsync(
                client: client,
                resumeId: resumeId,
                version: 1,
                name: "Second");
        IReadOnlyList<string> before = await StoredLibraryRows.ReadAsync(factory: factory, accountId: accountId);
        LibraryAnswer resumeOver = await ResumeCalls.RenameAsync(
                client: client,
                resumeId: resumeId,
                version: 2,
                name: "Third");
        HttpStatusCode libraryOver = await SaveAsync(client: client, accountId: accountId, version: 1);

        saved.ShouldBe(expected: HttpStatusCode.OK);
        renamed.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: renamed.Text);
        resumeOver.ShouldRefuse(statusCode: HttpStatusCode.TooManyRequests, code: "RateLimited");
        libraryOver.ShouldBe(expected: HttpStatusCode.TooManyRequests);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: accountId)).ShouldBe(expected: before);
        (await ResumeCalls.CreateAsync(client: other, libraryId: otherId, name: "First"))
                .StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        (await SaveAsync(client: other, accountId: otherId)).ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>Two routes with the limit share the one count of an account.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task LimitedRoutes_TwoRoutesOfOneAccount_ShareOneCount()
    {
        await using var shared = new ResumeApiFactory(testServices: LimitedRoute.AddTo);
        await using WebApplicationFactory<Program> factory = WithPermits(shared: shared, permits: "2");
        using HttpClient client = factory.CreateClient();
        Guid accountId = await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: FirstEmail);

        HttpStatusCode ofTheProfile = await SaveAsync(client: client, accountId: accountId);
        HttpStatusCode ofTheTestRoute = await ChangeItemAsync(client: client, id: OtherLibrary);
        HttpStatusCode profileOver = await SaveAsync(client: client, accountId: accountId, version: 1);
        HttpStatusCode testRouteOver = await ChangeItemAsync(client: client, id: OtherLibrary);

        ofTheProfile.ShouldBe(expected: HttpStatusCode.OK);
        ofTheTestRoute.ShouldBe(expected: HttpStatusCode.NoContent);
        profileOver.ShouldBe(expected: HttpStatusCode.TooManyRequests);
        testRouteOver.ShouldBe(expected: HttpStatusCode.TooManyRequests);
    }

    /// <summary>
    /// An id in the path that is no id is refused after the limit, so it takes a permit. Only a route that reads the
    /// id from any text shows it: a route whose pattern asks for an id is not found by such a path.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task LimitedRoute_PathWithoutAnId_TakesThePermit()
    {
        await using var shared = new ResumeApiFactory(testServices: LimitedRoute.AddTo);
        await using WebApplicationFactory<Program> factory = WithPermits(shared: shared, permits: "1");
        using HttpClient client = factory.CreateClient();
        await LibraryCalls.SignInNewAsync(factory: factory, client: client, email: FirstEmail);

        HttpStatusCode refused = await ChangeItemAsync(client: client, id: "no-id");
        HttpStatusCode next = await ChangeItemAsync(client: client, id: OtherLibrary);

        refused.ShouldBe(expected: HttpStatusCode.BadRequest);
        next.ShouldBe(expected: HttpStatusCode.TooManyRequests);
    }

    private const string PermitLimitKey = "RateLimits:ContentChange:PermitLimit";
    private const string WindowKey = "RateLimits:ContentChange:Window";
    private const string FirstEmail = "first@example.test";
    private const string OtherEmail = "other@example.test";
    private const string OtherLibrary = "0197a1c4-5b7e-7c3a-9a41-2f6d0e8b1c55";
    private const string RetryAfterHeader = "Retry-After: ";
    private const int DefaultWindowSeconds = 600;

    private static WebApplicationFactory<Program> WithSetting(ResumeApiFactory shared, string key, string value)
    {
        return shared.WithWebHostBuilder(configuration: builder => builder.UseSetting(key: key, value: value));
    }

    private static WebApplicationFactory<Program> WithPermits(ResumeApiFactory shared, string permits)
    {
        return WithSetting(shared: shared, key: PermitLimitKey, value: permits);
    }

    private static async Task<HttpStatusCode> SaveAsync(HttpClient client, Guid accountId, int? version = null)
    {
        LibraryAnswer answer = await LibraryCalls.PutProfileAsync(
                client: client,
                body: LibraryCalls.ProfileBody(libraryId: accountId, version: version));
        return answer.StatusCode;
    }

    private static async Task<HttpStatusCode> ChangeItemAsync(HttpClient client, string id)
    {
        using HttpResponseMessage response = await client.PutAsync(
                requestUri: $"{LimitedRoute.Path}/{id}",
                content: null,
                cancellationToken: TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    private static async Task<HttpStatusCode[]> ReadThreeTimesAsync(HttpClient client)
    {
        return
        [
            (await LibraryCalls.GetLibraryAsync(client: client)).StatusCode,
            (await LibraryCalls.GetLibraryAsync(client: client)).StatusCode,
            (await LibraryCalls.GetLibraryAsync(client: client)).StatusCode,
        ];
    }

    private static async Task ShouldHaveOneChangeLeftAsync(HttpClient client, Guid accountId)
    {
        HttpStatusCode last = await SaveAsync(client: client, accountId: accountId);
        HttpStatusCode overTheLimit = await SaveAsync(client: client, accountId: accountId, version: 1);

        last.ShouldBe(expected: HttpStatusCode.OK);
        overTheLimit.ShouldBe(expected: HttpStatusCode.TooManyRequests);
    }

    /// <summary>
    /// A route of the tests with an id in its path, which needs a session and has the limit. It stands outside the
    /// group of the library routes.
    /// </summary>
    private sealed class LimitedRoute : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return builder =>
            {
                next(builder);
                builder.UseEndpoints(configure: Map);
            };
        }

        internal const string Path = "/api/test/changes";

        internal static void AddTo(IServiceCollection services)
        {
            services.AddTransient<IStartupFilter, LimitedRoute>();
        }

        private static void Map(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPut(pattern: Path + "/{id}", handler: Change)
                    .RequireAuthorization()
                    .AddEndpointFilter<ContentChangeLimit>();
        }

        private static NoContent Change(Guid id)
        {
            id.ShouldBe(expected: new Guid(g: OtherLibrary));
            return TypedResults.NoContent();
        }
    }
}
