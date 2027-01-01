using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Net.Mime;
using System.Text;
using System.Text.Json.Nodes;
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
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.API.Protection;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Protection;

/// <summary>
/// Proofs of the limit of library changes. It counts the changes of one account over every route it stands on,
/// whichever client sends them, and never counts them for another account. A change over the limit answers 429 as
/// every other limit does. A host whose permit limit or window is not positive does not start, so the limit
/// cannot be switched off by a wrong number. The limited routes of this class exist only in the tests, so these
/// proofs depend on no library route. Every call of a test host comes from no client address, so all accounts of
/// a test share one.
/// </summary>
public sealed class LibraryChangeLimitTests
{
    /// <summary>
    /// A host whose permit limit of library changes is zero does not start, and the one failure it reports names
    /// that setting.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_LibraryChangePermitZero_FailsAndNamesTheSetting()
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
    /// A host whose window of library changes is zero does not start, and the one failure it reports names that
    /// setting.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_LibraryChangeWindowZero_FailsAndNamesTheSetting()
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
    /// On a host whose limit is two changes, two clients of one account change something through two routes, and
    /// the third change of the account answers 429 as <c>application/problem+json</c> with the code
    /// <c>RateLimited</c> and a <c>Retry-After</c> header in whole seconds, greater than zero and not above the
    /// window: the routes and the clients share one count.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task LimitedRoutes_OneAccountFromTwoClients_ShareOneCount()
    {
        await using var shared = new ResumeApiFactory(testServices: LimitedRoutes.AddTo);
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: PermitLimitKey,
                value: "2");
        using HttpClient first = await CreateSignedInAsync(factory: factory, email: FirstEmail);
        using HttpClient second = factory.CreateClient();
        await TestAccounts.SignInAsync(client: second, email: FirstEmail);

        HttpStatusCode firstChange = await ChangeAsync(client: first, path: LimitedRoutes.FirstPath);
        HttpStatusCode secondChange = await ChangeAsync(client: second, path: LimitedRoutes.SecondPath);
        using HttpResponseMessage third = await SendAsync(
                client: first,
                path: LimitedRoutes.FirstPath,
                content: ValidBody());

        firstChange.ShouldBe(expected: HttpStatusCode.NoContent);
        secondChange.ShouldBe(expected: HttpStatusCode.NoContent);
        await ShouldBeOverTheLimitAsync(response: third);
    }

    /// <summary>
    /// On a host whose limit is one change, an account that used up its number is refused, and the first change of
    /// another account from the same address passes.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task LimitedRoute_TwoAccountsFromOneAddress_CountApart()
    {
        await using var shared = new ResumeApiFactory(testServices: LimitedRoutes.AddTo);
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: PermitLimitKey,
                value: "1");
        using HttpClient first = await CreateSignedInAsync(factory: factory, email: FirstEmail);
        using HttpClient other = await CreateSignedInAsync(factory: factory, email: OtherEmail);

        HttpStatusCode firstChange = await ChangeAsync(client: first, path: LimitedRoutes.FirstPath);
        HttpStatusCode overTheLimit = await ChangeAsync(client: first, path: LimitedRoutes.FirstPath);
        HttpStatusCode ofTheOther = await ChangeAsync(client: other, path: LimitedRoutes.FirstPath);

        firstChange.ShouldBe(expected: HttpStatusCode.NoContent);
        overTheLimit.ShouldBe(expected: HttpStatusCode.TooManyRequests);
        ofTheOther.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// A request without the request header takes no permit: on a host whose limit is one change, the account
    /// still has its one change after it, and only that one.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task LimitedRoute_RequestWithoutTheHeader_TakesNoPermit()
    {
        await using var shared = new ResumeApiFactory(testServices: LimitedRoutes.AddTo);
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: PermitLimitKey,
                value: "1");
        using HttpClient client = await CreateSignedInAsync(factory: factory, email: FirstEmail);
        client.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();

        HttpStatusCode refused = await ChangeAsync(client: client, path: LimitedRoutes.FirstPath);

        refused.ShouldBe(expected: HttpStatusCode.BadRequest);
        client.DefaultRequestHeaders.Add(name: ApiHeaders.Request, value: ApiHeaders.RequestValue);
        await ShouldHaveOneChangeLeftAsync(client: client);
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
    [InlineData("{\"language\":1}", MediaTypeNames.Application.Json, HttpStatusCode.BadRequest)]
    [InlineData("language=en", MediaTypeNames.Application.FormUrlEncoded, HttpStatusCode.UnsupportedMediaType)]
    public async Task LimitedRoute_BodyThatCannotBeRead_TakesNoPermit(
            string body,
            string mediaType,
            HttpStatusCode expected)
    {
        await using var shared = new ResumeApiFactory(testServices: LimitedRoutes.AddTo);
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: PermitLimitKey,
                value: "1");
        using HttpClient client = await CreateSignedInAsync(factory: factory, email: FirstEmail);

        using HttpResponseMessage refused = await SendAsync(
                client: client,
                path: LimitedRoutes.FirstPath,
                content: new StringContent(content: body, encoding: Encoding.UTF8, mediaType: mediaType));

        refused.StatusCode.ShouldBe(expected: expected);
        await ShouldHaveOneChangeLeftAsync(client: client);
    }

    /// <summary>
    /// A request that reaches the limit takes a permit also when it is refused after that: a request with an
    /// empty body, with the JSON value <c>null</c> or with an id in its path that is no id, and a change that the
    /// endpoint itself refuses. On a host whose limit is one change, the account has no change left after it.
    /// </summary>
    /// <param name="path">The path of the request.</param>
    /// <param name="body">The text of the body.</param>
    /// <param name="expected">The status of the answer.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(LimitedRoutes.FirstPath, "", HttpStatusCode.BadRequest)]
    [InlineData(LimitedRoutes.FirstPath, "null", HttpStatusCode.BadRequest)]
    [InlineData(LimitedRoutes.RefusingPath + "/no-id", ValidJson, HttpStatusCode.BadRequest)]
    [InlineData(LimitedRoutes.RefusingPath + "/" + ItemId, ValidJson, HttpStatusCode.Conflict)]
    public async Task LimitedRoute_RefusedAfterTheLimit_TakesThePermit(
            string path,
            string body,
            HttpStatusCode expected)
    {
        await using var shared = new ResumeApiFactory(testServices: LimitedRoutes.AddTo);
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: PermitLimitKey,
                value: "1");
        using HttpClient client = await CreateSignedInAsync(factory: factory, email: FirstEmail);

        using HttpResponseMessage refused = await SendAsync(
                client: client,
                path: path,
                content: new StringContent(
                        content: body,
                        encoding: Encoding.UTF8,
                        mediaType: MediaTypeNames.Application.Json));
        HttpStatusCode next = await ChangeAsync(client: client, path: LimitedRoutes.FirstPath);

        refused.StatusCode.ShouldBe(expected: expected);
        next.ShouldBe(expected: HttpStatusCode.TooManyRequests);
    }

    /// <summary>
    /// A call without a session is answered 401 on a route that needs one, however often it comes, and takes no
    /// permit of an account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task LimitedRoute_WithoutASession_Answers401AndTakesNoPermit()
    {
        await using var shared = new ResumeApiFactory(testServices: LimitedRoutes.AddTo);
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: PermitLimitKey,
                value: "1");
        using HttpClient signedIn = await CreateSignedInAsync(factory: factory, email: FirstEmail);
        using HttpClient anonymous = factory.CreateClient();

        HttpStatusCode first = await ChangeAsync(client: anonymous, path: LimitedRoutes.FirstPath);
        HttpStatusCode second = await ChangeAsync(client: anonymous, path: LimitedRoutes.FirstPath);

        first.ShouldBe(expected: HttpStatusCode.Unauthorized);
        second.ShouldBe(expected: HttpStatusCode.Unauthorized);
        await ShouldHaveOneChangeLeftAsync(client: signedIn);
    }

    /// <summary>
    /// A request whose principal names no account reaches the endpoint, which has to answer it: the limit has no
    /// account to count it for and never counts such requests together.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task LimitedRoute_PrincipalWithoutAnAccount_ReachesTheEndpoint()
    {
        await using var shared = new ResumeApiFactory(testServices: LimitedRoutes.AddTo);
        await using WebApplicationFactory<Program> factory = WithSetting(
                shared: shared,
                key: PermitLimitKey,
                value: "1");
        using HttpClient client = factory.CreateClient();

        HttpStatusCode first = await ChangeAsync(client: client, path: LimitedRoutes.OpenPath);
        HttpStatusCode second = await ChangeAsync(client: client, path: LimitedRoutes.OpenPath);

        first.ShouldBe(expected: HttpStatusCode.NoContent);
        second.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    private const string PermitLimitKey = "RateLimits:LibraryChange:PermitLimit";
    private const string WindowKey = "RateLimits:LibraryChange:Window";
    private const string FirstEmail = "first@example.test";
    private const string OtherEmail = "other@example.test";
    private const string ItemId = "0197a1c4-5b7e-7c3a-9a41-2f6d0e8b1c55";
    private const string ValidJson = "{\"language\":\"en\"}";
    private const string ProblemMediaType = "application/problem+json";
    private const string RetryAfterHeader = "Retry-After";
    private const int DefaultWindowSeconds = 600;

    private static WebApplicationFactory<Program> WithSetting(ResumeApiFactory shared, string key, string value)
    {
        return shared.WithWebHostBuilder(configuration: builder => builder.UseSetting(key: key, value: value));
    }

    private static async Task<HttpClient> CreateSignedInAsync(WebApplicationFactory<Program> factory, string email)
    {
        HttpClient client = factory.CreateClient();
        await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: email);
        await TestAccounts.SignInAsync(client: client, email: email);
        return client;
    }

    private static JsonContent ValidBody()
    {
        return JsonContent.Create(inputValue: new SetLanguageRequestDto(language: "en"));
    }

    private static async Task<HttpStatusCode> ChangeAsync(HttpClient client, string path)
    {
        using HttpResponseMessage response = await SendAsync(client: client, path: path, content: ValidBody());
        return response.StatusCode;
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, string path, HttpContent content)
    {
        using HttpContent sent = content;
        return await client.PutAsync(
                requestUri: path,
                content: sent,
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private static async Task ShouldHaveOneChangeLeftAsync(HttpClient client)
    {
        HttpStatusCode last = await ChangeAsync(client: client, path: LimitedRoutes.FirstPath);
        HttpStatusCode overTheLimit = await ChangeAsync(client: client, path: LimitedRoutes.FirstPath);

        last.ShouldBe(expected: HttpStatusCode.NoContent);
        overTheLimit.ShouldBe(expected: HttpStatusCode.TooManyRequests);
    }

    private static async Task ShouldBeOverTheLimitAsync(HttpResponseMessage response)
    {
        response.StatusCode.ShouldBe(expected: HttpStatusCode.TooManyRequests);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(expected: ProblemMediaType);
        JsonObject? body = await response.Content.ReadFromJsonAsync<JsonObject>(
                cancellationToken: TestContext.Current.CancellationToken);
        body.ShouldNotBeNull();
        body["code"]?.GetValue<string>().ShouldBe(expected: "RateLimited");
        response.Headers.TryGetValues(name: RetryAfterHeader, values: out IEnumerable<string>? values)
                .ShouldBeTrue();
        string value = values.ShouldNotBeNull().ShouldHaveSingleItem();
        int.TryParse(
                s: value,
                style: NumberStyles.None,
                provider: CultureInfo.InvariantCulture,
                result: out int seconds).ShouldBeTrue(customMessage: value);
        seconds.ShouldBeInRange(from: 1, to: DefaultWindowSeconds);
    }

    /// <summary>
    /// The routes of the tests: two routes that change something and one with an id in its path that refuses every
    /// change, which need a session and stand in one group with the limit, and one route with the limit that needs
    /// no session.
    /// </summary>
    private sealed class LimitedRoutes : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return builder =>
            {
                next(builder);
                builder.UseEndpoints(configure: Map);
            };
        }

        internal const string FirstPath = "/api/test/changes/first";
        internal const string SecondPath = "/api/test/changes/second";
        internal const string RefusingPath = "/api/test/changes/refused";
        internal const string OpenPath = "/api/test/open-change";

        internal static void AddTo(IServiceCollection services)
        {
            services.AddTransient<IStartupFilter, LimitedRoutes>();
        }

        private static void Map(IEndpointRouteBuilder endpoints)
        {
            RouteGroupBuilder changes = endpoints.MapGroup(prefix: string.Empty);
            changes.RequireAuthorization();
            changes.AddEndpointFilter<LibraryChangeLimit>();
            changes.MapPut(pattern: FirstPath, handler: Change);
            changes.MapPut(pattern: SecondPath, handler: Change);
            changes.MapPut(pattern: RefusingPath + "/{id}", handler: Refuse);
            endpoints.MapPut(pattern: OpenPath, handler: Change).AddEndpointFilter<LibraryChangeLimit>();
        }

        private static NoContent Change(SetLanguageRequestDto request)
        {
            request.ShouldNotBeNull();
            return TypedResults.NoContent();
        }

        private static Conflict Refuse(Guid id, SetLanguageRequestDto request)
        {
            id.ShouldBe(expected: new Guid(g: ItemId));
            request.ShouldNotBeNull();
            return TypedResults.Conflict();
        }
    }
}
