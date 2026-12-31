using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.API.Protection;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Protection;

/// <summary>
/// Proofs of the four limits per client address: a route under a limit policy answers 429 as a problem body
/// with the code <c>RateLimited</c> and a <c>Retry-After</c> header once its limit is used up, each policy counts
/// on its own, the sign-in limit holds a spent permit for most of its window, and a host whose limit numbers
/// are not positive, or whose sign-in window does not outlast the lockout of an account, does not start. The
/// limited routes of this class exist only in the tests, so these proofs depend on no account route; the test
/// class of each account route proves the limit of that route. A test lowers a limit with a setting of its own
/// host. A test host has no client address, so every call of one host counts as one client; the two tests of
/// how a client address is counted, an IPv6 client by its network and an IPv4 client by its whole address,
/// give their clients an address with <see cref="ClientAddress"/>.
/// </summary>
public sealed class RateLimitTests
{
    /// <summary>
    /// On a host whose limit is two requests, a route under that limit policy passes two calls and answers the
    /// third with 429 as <c>application/problem+json</c> with the code <c>RateLimited</c>, a <c>traceId</c>, and
    /// a <c>Retry-After</c> header that is a whole number of seconds, greater than zero and not above the
    /// window. The sign-in policy counts in a sliding window, whose limiter names no time to wait, and the
    /// sign-up policy in a fixed window, whose limiter names one: both answers carry the header.
    /// </summary>
    /// <param name="permitLimitKey">The setting that holds the permit limit of the policy.</param>
    /// <param name="path">The route of the test that is under the policy.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(SignInPermitLimitKey, LimitedRoutes.SignInPath)]
    [InlineData(SignUpPermitLimitKey, LimitedRoutes.SignUpPath)]
    public async Task LimitedRoute_OverTheLimit_Returns429WithRetryAfterAndTheCode(
            string permitLimitKey,
            string path)
    {
        await using var shared = new ResumeApiFactory(testServices: LimitedRoutes.AddTo);
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(key: permitLimitKey, value: "2"));
        using HttpClient client = factory.CreateClient();

        Answer first = await GetAsync(client: client, path: path);
        Answer second = await GetAsync(client: client, path: path);
        Answer third = await GetAsync(client: client, path: path);

        first.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        second.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        third.StatusCode.ShouldBe(expected: HttpStatusCode.TooManyRequests);
        third.MediaType.ShouldBe(expected: ProblemMediaType);
        JsonObject body = third.Body();
        TextOf(node: body["code"]).ShouldBe(expected: "RateLimited");
        TextOf(node: body["traceId"]).ShouldNotBeNullOrWhiteSpace();
        int retryAfterSeconds = third.RetryAfterSeconds();
        retryAfterSeconds.ShouldBeGreaterThan(expected: 0);
        retryAfterSeconds.ShouldBeLessThanOrEqualTo(expected: DefaultWindowSeconds);
    }

    /// <summary>
    /// A route without a limit policy is never limited, also on a host whose four limits are one request each.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RouteWithoutAPolicy_ManyCalls_IsNeverLimited()
    {
        await using var shared = new ResumeApiFactory(testServices: LimitedRoutes.AddTo);
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                settings: [.. _permitLimitKeys.Select(selector: key => Setting(key: key, value: "1"))]);
        using HttpClient client = factory.CreateClient();

        for (int call = 0; call < ManyCalls; call++)
        {
            Answer answer = await GetAsync(client: client, path: LimitedRoutes.UnlimitedPath);
            answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        }
    }

    /// <summary>
    /// Each policy counts on its own: on a host whose sign-in limit and sign-up limit are one request each, the
    /// sign-in route is over its limit after one call, and the sign-up route still passes its first call.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task TwoPolicies_OneOverItsLimit_TheOtherStillPasses()
    {
        await using var shared = new ResumeApiFactory(testServices: LimitedRoutes.AddTo);
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(key: SignInPermitLimitKey, value: "1"),
                Setting(key: SignUpPermitLimitKey, value: "1"));
        using HttpClient client = factory.CreateClient();

        Answer signIn = await GetAsync(client: client, path: LimitedRoutes.SignInPath);
        Answer signInAgain = await GetAsync(client: client, path: LimitedRoutes.SignInPath);
        Answer signUp = await GetAsync(client: client, path: LimitedRoutes.SignUpPath);

        signIn.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        signInAgain.StatusCode.ShouldBe(expected: HttpStatusCode.TooManyRequests);
        signUp.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>
    /// A host with the limits of the factory, which no test reaches, passes ten calls of each of the four limited
    /// routes: a test that does not prove a limit never meets one.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task LimitedRoute_DefaultTestHost_IsNotLimitedByTenCalls()
    {
        await using var factory = new ResumeApiFactory(testServices: LimitedRoutes.AddTo);
        using HttpClient client = factory.CreateClient();

        foreach (string path in _limitedPaths)
        {
            for (int call = 0; call < TenCalls; call++)
            {
                Answer answer = await GetAsync(client: client, path: path);
                answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: path);
            }
        }
    }

    /// <summary>
    /// A host whose setting <c>RateLimits:SignIn:PermitLimit</c> is zero does not start, and the one failure it
    /// reports names that setting: a limit cannot be switched off by a wrong number.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_PermitLimitZero_FailsAndNamesTheSetting()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(key: SignInPermitLimitKey, value: "0"));

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Failures.ShouldHaveSingleItem().ShouldContain(
                expected: SignInPermitLimitKey,
                caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// A host whose setting <c>RateLimits:ForgotPassword:Window</c> is zero does not start, and the one failure
    /// it reports names that setting.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_WindowZero_FailsAndNamesTheSetting()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(key: ForgotPasswordWindowKey, value: "00:00:00"));

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Failures.ShouldHaveSingleItem().ShouldContain(
                expected: ForgotPasswordWindowKey,
                caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// A host whose sign-in window is ten minutes and whose accounts stay locked for nine minutes does not
    /// start: a spent permit of the sign-in limit can come back after nine tenths of the window, which is not
    /// longer than the lockout. The one failure names both settings and neither value.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_SignInWindowDoesNotOutlastTheLockout_FailsAndNamesBothSettings()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(key: SignInWindowKey, value: "00:10:00"),
                Setting(key: LockoutDurationKey, value: "00:09:00"));

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        string failure = exception.Failures.ShouldHaveSingleItem();
        failure.ShouldContain(expected: SignInWindowKey, caseSensitivity: Case.Sensitive);
        failure.ShouldContain(expected: LockoutDurationKey, caseSensitivity: Case.Sensitive);
        failure.ShouldNotContain(expected: "00:10:00", caseSensitivity: Case.Sensitive);
        failure.ShouldNotContain(expected: "00:09:00", caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// The same host with a lockout of eight minutes and fifty-nine seconds starts: nine tenths of the sign-in
    /// window are one second longer than the lockout.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_SignInWindowOutlastsTheLockout_Starts()
    {
        await using var shared = new ResumeApiFactory(testServices: LimitedRoutes.AddTo);
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(key: SignInWindowKey, value: "00:10:00"),
                Setting(key: LockoutDurationKey, value: "00:08:59"));
        using HttpClient client = factory.CreateClient();

        Answer answer = await GetAsync(client: client, path: LimitedRoutes.SignInPath);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>
    /// The sign-in limit holds a spent permit for most of its window: on a host whose sign-in limit is one
    /// request in four seconds, with a lockout of one second, the first call passes and a call two seconds
    /// later, after half the window, answers 429.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SignInPolicy_SpentPermit_IsStillHeldAfterHalfTheWindow()
    {
        await using var shared = new ResumeApiFactory(testServices: LimitedRoutes.AddTo);
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(key: SignInPermitLimitKey, value: "1"),
                Setting(key: SignInWindowKey, value: "00:00:04"),
                Setting(key: LockoutDurationKey, value: "00:00:01"));
        using HttpClient client = factory.CreateClient();

        Answer first = await GetAsync(client: client, path: LimitedRoutes.SignInPath);
        await Task.Delay(delay: _halfTheShortWindow, cancellationToken: TestContext.Current.CancellationToken);
        Answer afterHalfTheWindow = await GetAsync(client: client, path: LimitedRoutes.SignInPath);

        first.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        afterHalfTheWindow.StatusCode.ShouldBe(expected: HttpStatusCode.TooManyRequests);
    }

    /// <summary>
    /// An IPv6 client is counted by its network, the first 64 bits of its address, because one subscriber holds
    /// a whole such network and can send from any address in it. On a host whose limit is one request, the first
    /// call from an address passes, a call from another address of the same network answers 429, and a call
    /// from an address of the neighbouring network still passes.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task LimitedRoute_TwoAddressesOfOneIpv6Network_ShareOneLimit()
    {
        await using var shared = new ResumeApiFactory(testServices: AddLimitedRoutesAndClientAddresses);
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(key: SignUpPermitLimitKey, value: "1"));
        using HttpClient first = ClientAddress.CreateClient(factory: factory, address: "2001:db8:1:2::1");
        using HttpClient sameNetwork = ClientAddress.CreateClient(
                factory: factory,
                address: "2001:db8:1:2:ffff:ffff:ffff:ffff");
        using HttpClient otherNetwork = ClientAddress.CreateClient(factory: factory, address: "2001:db8:1:3::1");

        Answer firstCall = await GetAsync(client: first, path: LimitedRoutes.SignUpPath);
        Answer fromTheSameNetwork = await GetAsync(client: sameNetwork, path: LimitedRoutes.SignUpPath);
        Answer fromTheOtherNetwork = await GetAsync(client: otherNetwork, path: LimitedRoutes.SignUpPath);

        firstCall.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        fromTheSameNetwork.StatusCode.ShouldBe(expected: HttpStatusCode.TooManyRequests);
        fromTheOtherNetwork.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>
    /// An IPv4 client is counted by its whole address, also when the address arrives in its IPv6-mapped form. On
    /// a host whose limit is one request, the first call from an address passes, a call from the same address
    /// in its mapped form answers 429, and a call from the next address passes, in the plain form and in the
    /// mapped form alike: mapped addresses are not grouped into one network.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task LimitedRoute_Ipv4AndMappedAddresses_CountByTheWholeAddress()
    {
        await using var shared = new ResumeApiFactory(testServices: AddLimitedRoutesAndClientAddresses);
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(key: SignUpPermitLimitKey, value: "1"));
        using HttpClient first = ClientAddress.CreateClient(factory: factory, address: "192.0.2.1");
        using HttpClient firstMapped = ClientAddress.CreateClient(factory: factory, address: "::ffff:192.0.2.1");
        using HttpClient second = ClientAddress.CreateClient(factory: factory, address: "192.0.2.2");
        using HttpClient thirdMapped = ClientAddress.CreateClient(factory: factory, address: "::ffff:192.0.2.3");

        Answer firstCall = await GetAsync(client: first, path: LimitedRoutes.SignUpPath);
        Answer sameAddressMapped = await GetAsync(client: firstMapped, path: LimitedRoutes.SignUpPath);
        Answer nextAddress = await GetAsync(client: second, path: LimitedRoutes.SignUpPath);
        Answer anotherAddressMapped = await GetAsync(client: thirdMapped, path: LimitedRoutes.SignUpPath);

        firstCall.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        sameAddressMapped.StatusCode.ShouldBe(expected: HttpStatusCode.TooManyRequests);
        nextAddress.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        anotherAddressMapped.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
    }

    /// <summary>
    /// A request over a limit still writes its request log line, with the path and the status code 429: the
    /// rate limiter stands after request logging, so a refused request leaves a trace.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task LimitedRoute_OverTheLimit_WritesTheRequestLogLine()
    {
        using var logs = new CapturedLogs();
        await using var shared = new ResumeApiFactory(testServices: services =>
        {
            LimitedRoutes.AddTo(services: services);
            services.AddSingleton<ILoggerProvider>(implementationInstance: logs);
        });
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(key: SignInPermitLimitKey, value: "1"));
        using HttpClient client = factory.CreateClient();

        Answer first = await GetAsync(client: client, path: LimitedRoutes.SignInPath);
        Answer second = await GetAsync(client: client, path: LimitedRoutes.SignInPath);

        first.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        second.StatusCode.ShouldBe(expected: HttpStatusCode.TooManyRequests);
        IReadOnlyList<CapturedLogEntry> lines = logs.InCategory(category: RequestLogCategory);
        lines.Count.ShouldBe(expected: 2);
        lines[1].Value(name: "StatusCode").ShouldBe(expected: "429");
        lines[1].Value(name: "Path").ShouldBe(expected: LimitedRoutes.SignInPath);
    }

    private const string ProblemMediaType = "application/problem+json";
    private const string RequestLogCategory = "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware";
    private const string RetryAfterHeader = "Retry-After";
    private const string SignInPermitLimitKey = "RateLimits:SignIn:PermitLimit";
    private const string SignUpPermitLimitKey = "RateLimits:SignUp:PermitLimit";
    private const string SignInWindowKey = "RateLimits:SignIn:Window";
    private const string ForgotPasswordWindowKey = "RateLimits:ForgotPassword:Window";
    private const string LockoutDurationKey = "Account:LockoutDuration";
    private const int DefaultWindowSeconds = 600;
    private const int ManyCalls = 20;
    private const int TenCalls = 10;

    private static readonly TimeSpan _halfTheShortWindow = TimeSpan.FromSeconds(seconds: 2);

    private static readonly string[] _permitLimitKeys =
    [
        SignUpPermitLimitKey,
        SignInPermitLimitKey,
        "RateLimits:ResendVerification:PermitLimit",
        "RateLimits:ForgotPassword:PermitLimit",
    ];

    private static readonly string[] _limitedPaths =
    [
        LimitedRoutes.SignUpPath,
        LimitedRoutes.SignInPath,
        LimitedRoutes.ResendVerificationPath,
        LimitedRoutes.ForgotPasswordPath,
    ];

    private static KeyValuePair<string, string> Setting(string key, string value)
    {
        return KeyValuePair.Create(key: key, value: value);
    }

    private static void AddLimitedRoutesAndClientAddresses(IServiceCollection services)
    {
        LimitedRoutes.AddTo(services: services);
        ClientAddress.AddTo(services: services);
    }

    private static WebApplicationFactory<Program> WithSettings(
            ResumeApiFactory shared,
            params KeyValuePair<string, string>[] settings)
    {
        return shared.WithWebHostBuilder(configuration: builder =>
        {
            foreach (KeyValuePair<string, string> setting in settings)
            {
                builder.UseSetting(key: setting.Key, value: setting.Value);
            }
        });
    }

    private static async Task<Answer> GetAsync(HttpClient client, string path)
    {
        using HttpResponseMessage response = await client.GetAsync(
                requestUri: path,
                cancellationToken: TestContext.Current.CancellationToken);
        string text = await response.Content.ReadAsStringAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        string[] retryAfter = response.Headers.TryGetValues(
                name: RetryAfterHeader,
                values: out IEnumerable<string>? values)
                ? [.. values]
                : [];
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                text: text,
                retryAfter: retryAfter);
    }

    private static string? TextOf(JsonNode? node)
    {
        return node?.GetValue<string>();
    }

    private sealed class Answer
    {
        internal Answer(HttpStatusCode statusCode, string? mediaType, string text, IReadOnlyList<string> retryAfter)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            _text = text;
            _retryAfter = retryAfter;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal JsonObject Body()
        {
            var body = JsonNode.Parse(json: _text);
            body.ShouldNotBeNull();
            return body.AsObject();
        }

        internal int RetryAfterSeconds()
        {
            string value = _retryAfter.ShouldHaveSingleItem();
            int.TryParse(
                    s: value,
                    style: NumberStyles.None,
                    provider: CultureInfo.InvariantCulture,
                    result: out int seconds).ShouldBeTrue(customMessage: value);
            return seconds;
        }

        private readonly string _text;
        private readonly IReadOnlyList<string> _retryAfter;
    }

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

        internal const string SignUpPath = "/test/limited/sign-up";
        internal const string SignInPath = "/test/limited/sign-in";
        internal const string ResendVerificationPath = "/test/limited/resend-verification";
        internal const string ForgotPasswordPath = "/test/limited/forgot-password";
        internal const string UnlimitedPath = "/test/unlimited";

        internal static void AddTo(IServiceCollection services)
        {
            services.AddTransient<IStartupFilter, LimitedRoutes>();
        }

        private static void Map(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet(pattern: SignUpPath, handler: AnswerOk)
                    .RequireRateLimiting(policyName: SignUpLimitPolicy.Name);
            endpoints.MapGet(pattern: SignInPath, handler: AnswerOk)
                    .RequireRateLimiting(policyName: SignInLimitPolicy.Name);
            endpoints.MapGet(pattern: ResendVerificationPath, handler: AnswerOk)
                    .RequireRateLimiting(policyName: ResendVerificationLimitPolicy.Name);
            endpoints.MapGet(pattern: ForgotPasswordPath, handler: AnswerOk)
                    .RequireRateLimiting(policyName: ForgotPasswordLimitPolicy.Name);
            endpoints.MapGet(pattern: UnlimitedPath, handler: AnswerOk);
        }

        private static Ok AnswerOk()
        {
            return TypedResults.Ok();
        }
    }
}
