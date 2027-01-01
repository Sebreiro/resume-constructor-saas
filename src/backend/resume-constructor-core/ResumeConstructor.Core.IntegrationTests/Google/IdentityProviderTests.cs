using System;
using System.Buffers.Text;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using ResumeConstructor.Core.Integration.Abstractions.Identity;
using ResumeConstructor.Core.Integration.Google;
using ResumeConstructor.Core.Integration.GoogleStandIn;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Proofs of the identity port on the real host: the client of the identity provider, taken from the services
/// of a test host as <see cref="IIdentityProvider"/>, against the Google stand-in that the same host serves.
/// Every call of the client to its provider goes through the handler of the in-process server, so no test opens
/// a port or leaves the process. A Development host finds the stand-in there; a Production host finds an unknown
/// path, which is a provider that cannot be reached. A test that redeems a code signs in at the page of the
/// stand-in first, as a browser would, and reads the code of the redirect.
/// </summary>
public sealed class IdentityProviderTests
{
    /// <summary>
    /// The address to go to is the authorize endpoint of the stand-in's discovery document, with the code flow
    /// in its query: the response type <c>code</c>, the client id, the redirect address the caller gave, the
    /// scope <c>openid email</c>, the challenge method <c>S256</c>, <c>prompt=select_account</c>, and the state
    /// value and the nonce that are returned with the address.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task StartAsync_StandInProvider_ReturnsAnAddressOfTheAuthorizeEndpoint()
    {
        await using var host = new ResumeApiFactory();
        IIdentityProvider provider = PortOf(host: host);

        IdentityRequestDto request = await StartAsync(provider: provider);

        var address = new Uri(uriString: request.Address);
        address.GetLeftPart(part: UriPartial.Path).ShouldBe(expected: AuthorizeEndpoint);
        Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(queryString: address.Query);
        query["response_type"].ToString().ShouldBe(expected: "code");
        query["client_id"].ToString().ShouldBe(expected: ClientId);
        query["redirect_uri"].ToString().ShouldBe(expected: RedirectAddress);
        query["scope"].ToString().ShouldBe(expected: "openid email");
        query["code_challenge_method"].ToString().ShouldBe(expected: "S256");
        query["prompt"].ToString().ShouldBe(expected: "select_account");
        query["state"].ToString().ShouldBe(expected: request.State);
        query["nonce"].ToString().ShouldBe(expected: request.Nonce);
        query.Keys.Order(comparer: StringComparer.Ordinal).ShouldBe(expected: _queryNames);
    }

    /// <summary>
    /// Two starts share no value: the state value, the nonce and the PKCE verifier are new each time, and each
    /// is 43 characters long, the base64url text of 32 random bytes.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task StartAsync_Twice_ReturnsDifferentStateNonceAndVerifier()
    {
        await using var host = new ResumeApiFactory();
        IIdentityProvider provider = PortOf(host: host);

        IdentityRequestDto first = await StartAsync(provider: provider);
        IdentityRequestDto second = await StartAsync(provider: provider);

        string[] values =
        [
            first.State,
            first.Nonce,
            first.CodeVerifier,
            second.State,
            second.Nonce,
            second.CodeVerifier,
        ];
        values.ShouldAllBe(elementPredicate: value => value.Length == RandomLength);
        values.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: values.Length);
        values.Where(predicate: value => !IsBase64Url(text: value)).ShouldBeEmpty();
    }

    /// <summary>
    /// The <c>code_challenge</c> of the address is the base64url text of the SHA-256 of the verifier that is
    /// returned with the address, so the provider can check the verifier when the code is redeemed.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task StartAsync_AnyCall_ChallengeIsTheHashOfTheVerifier()
    {
        await using var host = new ResumeApiFactory();
        IIdentityProvider provider = PortOf(host: host);

        IdentityRequestDto request = await StartAsync(provider: provider);

        Dictionary<string, StringValues> query = QueryOf(address: request.Address);
        query["code_challenge"].ToString().ShouldBe(expected: ChallengeOf(verifier: request.CodeVerifier));
    }

    /// <summary>
    /// A host whose provider cannot be reached answers no address. A Production host asks its own process for
    /// the discovery document of its authority and gets <c>404</c>. The host asked once already, right after
    /// its start, and holds no configuration. Inside the next thirty seconds the port answers
    /// <see langword="null"/> without a call and without a log entry. Past them the call of the port asks
    /// again: the port answers <see langword="null"/>, the request log holds one request of the call, so the
    /// call stayed in the process, and the adapter writes one warning for it, which names the type of the
    /// exception and nothing of the request. The load at the start wrote the same two entries, one warning and
    /// one request line, so every load that fails writes one warning.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task StartAsync_ProviderNotReachable_ReturnsNull()
    {
        using var logs = new WholeLog();
        var clock = new TestClock(now: _start);
        await using var host = new ResumeApiFactory(
                environment: Environments.Production,
                testServices: services =>
                {
                    services.AddSingleton<TimeProvider>(implementationInstance: clock);
                    services.AddSingleton<ILoggerProvider>(implementationInstance: logs);
                });
        IIdentityProvider provider = PortOf(host: host);
        int started = logs.Entries.Count;

        IdentityRequestDto? inside = await provider.StartAsync(
                redirectAddress: RedirectAddress,
                cancellationToken: Token);
        int writtenInside = logs.Entries.Count - started;
        clock.Advance(by: _pastTheLeastReloadTime);
        IdentityRequestDto? request = await provider.StartAsync(
                redirectAddress: RedirectAddress,
                cancellationToken: Token);

        inside.ShouldBeNull();
        writtenInside.ShouldBe(expected: 0);
        request.ShouldBeNull();
        IReadOnlyList<LoggedEntry> entries = logs.Entries;
        ShouldBeOneFailedLoad(entries: [.. entries.Take(count: started)]);
        ShouldBeOneFailedLoad(entries: [.. entries.Skip(count: started)]);
    }

    /// <summary>
    /// The discovery document is read once and kept: several starts on one host ask the stand-in for the
    /// document one time, and for its keys one time.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task StartAsync_ManyCalls_LoadsTheDocumentOnce()
    {
        var calls = new ProviderCalls();
        await using var host = new ResumeApiFactory(testServices: calls.AddTo);
        IIdentityProvider provider = PortOf(host: host);

        for (int call = 0; call < ManyCalls; call++)
        {
            _ = await StartAsync(provider: provider);
        }

        calls.Paths.ShouldBe(expected: [DiscoveryPath, KeysPath]);
    }

    /// <summary>
    /// A code of the stand-in is redeemed for the identity of the person who signed in at its page: the subject
    /// the page gave, the e-mail address, and the flag that the provider calls the address verified.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_CodeOfTheStandIn_ReturnsSubjectAddressAndTheVerifiedFlag()
    {
        await using var host = new ResumeApiFactory();
        IIdentityProvider provider = PortOf(host: host);
        SignIn signIn = await SignInAtTheStandInAsync(host: host, provider: provider);

        IdentityOutcomeDto outcome = await RedeemAsync(provider: provider, redemption: signIn.Redemption());

        outcome.Succeeded.ShouldBeTrue();
        ExternalIdentityDto identity = outcome.Identity.ShouldNotBeNull();
        identity.Subject.ShouldBe(expected: Subject);
        identity.Email.ShouldBe(expected: Email);
        identity.EmailVerified.ShouldBeTrue();
    }

    /// <summary>
    /// An address the provider does not call verified is handed on with the flag as false: the sign-in itself
    /// succeeds, and the caller decides what an unverified address means.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_UnverifiedAddress_ReturnsTheFlagAsFalse()
    {
        await using var host = new ResumeApiFactory();
        IIdentityProvider provider = PortOf(host: host);
        SignIn signIn = await SignInAtTheStandInAsync(host: host, provider: provider, verified: false);

        IdentityOutcomeDto outcome = await RedeemAsync(provider: provider, redemption: signIn.Redemption());

        outcome.Succeeded.ShouldBeTrue();
        ExternalIdentityDto identity = outcome.Identity.ShouldNotBeNull();
        identity.Subject.ShouldBe(expected: Subject);
        identity.Email.ShouldBe(expected: Email);
        identity.EmailVerified.ShouldBeFalse();
    }

    /// <summary>
    /// A code is good once: the first redemption answers the identity, and the second one fails, because the
    /// provider refuses the exchange.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_CodeUsedTwice_FailsTheSecondTime()
    {
        using var logs = new WholeLog();
        await using ResumeApiFactory host = HostWith(logs: logs);
        IIdentityProvider provider = PortOf(host: host);
        SignIn signIn = await SignInAtTheStandInAsync(host: host, provider: provider);

        IdentityOutcomeDto first = await RedeemAsync(provider: provider, redemption: signIn.Redemption());
        IdentityOutcomeDto second = await RedeemAsync(provider: provider, redemption: signIn.Redemption());

        first.Succeeded.ShouldBeTrue();
        first.Identity.ShouldNotBeNull();
        ShouldHaveFailed(outcome: second);
        ShouldHaveRefusedTheExchange(logs: logs);
    }

    /// <summary>
    /// A code redeemed with another PKCE verifier than the one of its start fails: the provider refuses the
    /// exchange, so a code taken from another browser is worth nothing without the verifier the server kept.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_AnotherVerifier_Fails()
    {
        using var logs = new WholeLog();
        await using ResumeApiFactory host = HostWith(logs: logs);
        IIdentityProvider provider = PortOf(host: host);
        SignIn signIn = await SignInAtTheStandInAsync(host: host, provider: provider);

        IdentityOutcomeDto outcome = await RedeemAsync(
                provider: provider,
                redemption: signIn.Redemption(codeVerifier: OtherVerifier));

        ShouldHaveFailed(outcome: outcome);
        ShouldHaveRefusedTheExchange(logs: logs);
    }

    /// <summary>
    /// A code redeemed with another redirect address than the one of its start fails: the provider refuses the
    /// exchange.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_AnotherRedirectAddress_Fails()
    {
        using var logs = new WholeLog();
        await using ResumeApiFactory host = HostWith(logs: logs);
        IIdentityProvider provider = PortOf(host: host);
        SignIn signIn = await SignInAtTheStandInAsync(host: host, provider: provider);

        IdentityOutcomeDto outcome = await RedeemAsync(
                provider: provider,
                redemption: signIn.Redemption(redirectAddress: OtherRedirectAddress));

        ShouldHaveFailed(outcome: outcome);
        ShouldHaveRefusedTheExchange(logs: logs);
    }

    /// <summary>
    /// A code redeemed with another nonce than the one of its start fails. The provider gives its tokens, and
    /// the ID token is refused because its nonce is not the one the caller kept: the one warning of the adapter
    /// names the exception of the nonce check.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_AnotherNonce_Fails()
    {
        using var logs = new WholeLog();
        await using ResumeApiFactory host = HostWith(logs: logs);
        IIdentityProvider provider = PortOf(host: host);
        SignIn signIn = await SignInAtTheStandInAsync(host: host, provider: provider);

        IdentityOutcomeDto outcome = await RedeemAsync(
                provider: provider,
                redemption: signIn.Redemption(nonce: OtherNonce));

        ShouldHaveFailed(outcome: outcome);
        LoggedEntry warning = logs.OfTheAdapter().ShouldHaveSingleItem();
        warning.Level.ShouldBe(expected: LogLevel.Warning);
        warning.EventId.ShouldBe(expected: RedeemFailedEventId);
        warning.Text.ShouldContain(expected: NonceException);
    }

    /// <summary>A code the provider never gave fails: the provider refuses the exchange.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_UnknownCode_Fails()
    {
        using var logs = new WholeLog();
        await using ResumeApiFactory host = HostWith(logs: logs);
        IIdentityProvider provider = PortOf(host: host);
        SignIn signIn = await SignInAtTheStandInAsync(host: host, provider: provider);

        IdentityOutcomeDto outcome = await RedeemAsync(
                provider: provider,
                redemption: signIn.Redemption(code: UnknownCode));

        ShouldHaveFailed(outcome: outcome);
        ShouldHaveRefusedTheExchange(logs: logs);
    }

    /// <summary>
    /// A failed redemption writes nothing secret. One host, which writes every level of its default categories,
    /// redeems a code, then fails twice: once on the nonce check, after the provider gave its tokens, and once
    /// on a code the provider refuses. The adapter writes one warning for each failure, which names the type of
    /// the exception or the status code. No entry the whole host writes during the three redemptions holds a
    /// code, the verifier, a nonce, the state value, the subject, the client secret, the access token or a part
    /// of an ID token. The sign-in at the page of the stand-in is the step of the browser that the test arranges:
    /// the entries the host wrote before the first redemption are not read here.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_AnyFailure_LogsNoCodeAndNoToken()
    {
        using var logs = new WholeLog();
        var calls = new ProviderCalls();
        await using ResumeApiFactory shared = HostWith(logs: logs, calls: calls);
        await using WebApplicationFactory<Program> host = shared.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: "Logging:LogLevel:Default", value: EveryLevel));
        IIdentityProvider provider = PortOf(host: host);
        SignIn redeemed = await SignInAtTheStandInAsync(host: host, provider: provider);
        SignIn refused = await SignInAtTheStandInAsync(host: host, provider: provider);
        int arranged = logs.Entries.Count;

        IdentityOutcomeDto done = await RedeemAsync(provider: provider, redemption: redeemed.Redemption());
        IdentityOutcomeDto wrongNonce = await RedeemAsync(
                provider: provider,
                redemption: refused.Redemption(nonce: OtherNonce));
        IdentityOutcomeDto wrongCode = await RedeemAsync(
                provider: provider,
                redemption: refused.Redemption(code: UnknownCode));

        done.Succeeded.ShouldBeTrue();
        ShouldHaveFailed(outcome: wrongNonce);
        ShouldHaveFailed(outcome: wrongCode);
        IReadOnlyList<LoggedEntry> warnings = logs.OfTheAdapter();
        warnings.Select(selector: entry => entry.EventId)
                .ShouldBe(expected: [RedeemFailedEventId, ExchangeRefusedEventId]);
        warnings[0].Text.ShouldContain(expected: NonceException);
        warnings[1].Text.ShouldContain(expected: "StatusCode=400");
        IReadOnlyList<LoggedEntry> written = [.. logs.Entries.Skip(count: arranged)];
        written.Any(predicate: entry => entry.Level < LogLevel.Information).ShouldBeTrue();
        ShouldHoldNone(entries: written, secrets: SecretsOf(signIns: [redeemed, refused], calls: calls));
    }

    private const string PublicAddress = "https://app.test";
    private const string RedirectAddress = PublicAddress + "/api/account/google/callback";
    private const string AuthorizeEndpoint = PublicAddress + GoogleStandInRegistration.BasePath + "/authorize";
    private const string DiscoveryPath = GoogleStandInRegistration.BasePath + "/.well-known/openid-configuration";
    private const string KeysPath = GoogleStandInRegistration.BasePath + "/keys";

    /// <summary>The client id of the Development settings file, the one client the stand-in knows.</summary>
    private const string ClientId = "resume-constructor-local";

    /// <summary>The client secret of the Development settings file, a value of the local run only.</summary>
    private const string ClientSecret = "local-stand-in-not-a-secret";

    private const string Email = "ada@example.test";
    private const string Subject = "subject-of-the-test-0001";
    private const string OtherRedirectAddress = PublicAddress + "/api/account/google/other";
    private const string UnknownCode = "a-code-the-stand-in-never-gave-0123456789ab";
    private const string OtherNonce = "another-nonce-than-the-one-of-the-start-012";
    private const string OtherVerifier = "another-verifier-than-the-one-of-the-start-";

    private const string AdapterNamespace = "ResumeConstructor.Core.Integration.Google";
    private const string RequestLogCategory = "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware";
    private const string NonceException = "OpenIdConnectProtocolInvalidNonceException";
    private const string EveryLevel = "Trace";
    private const int ConfigurationLoadFailedEventId = 6000;
    private const int RedeemFailedEventId = 6001;
    private const int ExchangeRefusedEventId = 6002;
    private const int RandomLength = 43;
    private const int ManyCalls = 5;

    private static readonly DateTimeOffset _start = new(
            year: 2026,
            month: 12,
            day: 31,
            hour: 12,
            minute: 0,
            second: 0,
            offset: TimeSpan.Zero);

    /// <summary>A load that failed is tried again after thirty seconds at the earliest.</summary>
    private static readonly TimeSpan _pastTheLeastReloadTime = TimeSpan.FromSeconds(seconds: 31);

    private static readonly string[] _queryNames =
    [
        "client_id",
        "code_challenge",
        "code_challenge_method",
        "nonce",
        "prompt",
        "redirect_uri",
        "response_type",
        "scope",
        "state",
    ];

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    /// <summary>Takes the identity port from the services of a host, which starts the host.</summary>
    private static IIdentityProvider PortOf(WebApplicationFactory<Program> host)
    {
        return host.Services.GetService<IIdentityProvider>().ShouldNotBeNull();
    }

    private static async Task<IdentityRequestDto> StartAsync(IIdentityProvider provider)
    {
        IdentityRequestDto? request = await provider.StartAsync(
                redirectAddress: RedirectAddress,
                cancellationToken: Token);
        return request.ShouldNotBeNull();
    }

    private static Task<IdentityOutcomeDto> RedeemAsync(IIdentityProvider provider, IdentityRedemptionDto redemption)
    {
        return provider.RedeemAsync(redemption: redemption, cancellationToken: Token);
    }

    /// <summary>
    /// A host that keeps its log whole for the test and, when asked, records the calls of the adapter.
    /// </summary>
    private static ResumeApiFactory HostWith(WholeLog logs, ProviderCalls? calls = null)
    {
        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<ILoggerProvider>(implementationInstance: logs);
            calls?.AddTo(services: services);
        });
    }

    /// <summary>
    /// Starts a sign-in through the port and signs in at the page of the stand-in as a browser would: the form of
    /// the page is sent for the address the port built, and the redirect brings the code with the state value
    /// of the start.
    /// </summary>
    private static async Task<SignIn> SignInAtTheStandInAsync(
            WebApplicationFactory<Program> host,
            IIdentityProvider provider,
            bool verified = true)
    {
        IdentityRequestDto request = await StartAsync(provider: provider);
        using HttpClient client = host.CreateClient(
                options: new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        Uri redirect = await StandInPage.SubmitAsync(
                client: client,
                address: request.Address,
                email: Email,
                verified: verified,
                subject: Subject);

        redirect.GetLeftPart(part: UriPartial.Path).ShouldBe(expected: RedirectAddress);
        Dictionary<string, StringValues> returned = QueryHelpers.ParseQuery(queryString: redirect.Query);
        returned["state"].ToString().ShouldBe(expected: request.State);
        string code = returned["code"].ToString();
        code.ShouldNotBeNullOrWhiteSpace();
        return new SignIn(request: request, code: code);
    }

    private static void ShouldHaveFailed(IdentityOutcomeDto outcome)
    {
        outcome.Succeeded.ShouldBeFalse();
        outcome.Identity.ShouldBeNull();
    }

    /// <summary>
    /// The entries are those of one load of the configuration that failed inside the process: one warning of
    /// the adapter, which names the type of the exception and holds no address, and one request line, for the
    /// discovery document of the authority with the status 404.
    /// </summary>
    private static void ShouldBeOneFailedLoad(IReadOnlyList<LoggedEntry> entries)
    {
        LoggedEntry warning = entries
                .Where(predicate: entry => entry.Category.StartsWith(
                        value: AdapterNamespace + ".",
                        comparisonType: StringComparison.Ordinal))
                .ShouldHaveSingleItem();
        warning.Level.ShouldBe(expected: LogLevel.Warning);
        warning.EventId.ShouldBe(expected: ConfigurationLoadFailedEventId);
        warning.Text.ShouldContain(expected: typeof(HttpRequestException).FullName.ShouldNotBeNull());
        warning.Text.ShouldNotContain(expected: RedirectAddress);
        warning.Text.ShouldNotContain(expected: "http", caseSensitivity: Case.Sensitive);
        LoggedEntry asked = entries
                .Where(predicate: entry => string.Equals(
                        a: entry.Category,
                        b: RequestLogCategory,
                        comparisonType: StringComparison.Ordinal))
                .ShouldHaveSingleItem();
        asked.Text.ShouldContain(expected: "Path=/.well-known/openid-configuration");
        asked.Text.ShouldContain(expected: "StatusCode=404");
    }

    /// <summary>
    /// The adapter wrote one warning, and it says that the token endpoint refused the code with the status 400.
    /// </summary>
    private static void ShouldHaveRefusedTheExchange(WholeLog logs)
    {
        LoggedEntry warning = logs.OfTheAdapter().ShouldHaveSingleItem();
        warning.Level.ShouldBe(expected: LogLevel.Warning);
        warning.EventId.ShouldBe(expected: ExchangeRefusedEventId);
        warning.Text.ShouldContain(expected: "StatusCode=400");
    }

    /// <summary>
    /// The values no log entry may hold, each with the name a failed test calls it by: what the sign-ins of the
    /// test used, and the tokens the provider answered, the ID tokens in their three parts.
    /// </summary>
    private static List<KeyValuePair<string, string>> SecretsOf(IReadOnlyList<SignIn> signIns, ProviderCalls calls)
    {
        List<KeyValuePair<string, string>> secrets =
        [
            new(key: "the unknown code", value: UnknownCode),
            new(key: "the other nonce", value: OtherNonce),
            new(key: "the subject", value: Subject),
            new(key: "the client secret", value: ClientSecret),
        ];
        foreach (SignIn signIn in signIns)
        {
            secrets.Add(item: new(key: "a code", value: signIn.Code));
            secrets.Add(item: new(key: "a verifier", value: signIn.Request.CodeVerifier));
            secrets.Add(item: new(key: "a nonce", value: signIn.Request.Nonce));
            secrets.Add(item: new(key: "a state value", value: signIn.Request.State));
        }

        int answersWithTokens = 0;
        foreach (string answer in calls.TokenAnswers)
        {
            JsonObject tokens = JsonNode.Parse(json: answer).ShouldNotBeNull().AsObject();
            if (tokens["id_token"] is not JsonNode idToken)
            {
                continue;
            }

            answersWithTokens++;
            string accessToken = tokens["access_token"].ShouldNotBeNull().GetValue<string>();
            secrets.Add(item: new(key: "an access token", value: accessToken));
            secrets.AddRange(collection: idToken.GetValue<string>().Split(separator: '.')
                    .Select(selector: part => KeyValuePair.Create(key: "a part of an ID token", value: part)));
        }

        answersWithTokens.ShouldBe(expected: signIns.Count);
        return secrets;
    }

    private static void ShouldHoldNone(IReadOnlyList<LoggedEntry> entries, List<KeyValuePair<string, string>> secrets)
    {
        secrets.ShouldAllBe(elementPredicate: secret => secret.Value.Length > 0);
        string[] found =
        [
            .. secrets.SelectMany(selector: secret => entries
                    .Where(predicate: entry => entry.Text.Contains(
                            value: secret.Value,
                            comparisonType: StringComparison.Ordinal))
                    .Select(selector: entry => $"{secret.Key} in {entry.Category} (event {entry.EventId})")),
        ];
        found.ShouldBeEmpty();
    }

    private static Dictionary<string, StringValues> QueryOf(string address)
    {
        return QueryHelpers.ParseQuery(queryString: new Uri(uriString: address).Query);
    }

    private static bool IsBase64Url(string text)
    {
        return Base64Url.IsValid(base64UrlText: text);
    }

    private static string ChallengeOf(string verifier)
    {
        return Base64Url.EncodeToString(source: SHA256.HashData(source: Encoding.ASCII.GetBytes(s: verifier)));
    }

    /// <summary>
    /// One sign-in at the stand-in that a test redeems: what the port answered at its start, and the code the
    /// stand-in gave the browser.
    /// </summary>
    private sealed class SignIn
    {
        internal SignIn(IdentityRequestDto request, string code)
        {
            Request = request;
            Code = code;
        }

        internal IdentityRequestDto Request { get; }

        internal string Code { get; }

        /// <summary>
        /// Builds what the port needs to redeem the code: the values of this sign-in, each replaced by the value
        /// the test gives instead.
        /// </summary>
        internal IdentityRedemptionDto Redemption(
                string? code = null,
                string? redirectAddress = null,
                string? nonce = null,
                string? codeVerifier = null)
        {
            return new IdentityRedemptionDto(
                    code: code ?? Code,
                    redirectAddress: redirectAddress ?? RedirectAddress,
                    nonce: nonce ?? Request.Nonce,
                    codeVerifier: codeVerifier ?? Request.CodeVerifier);
        }
    }

    /// <summary>
    /// What the adapter asked of its provider on one host: the path of every request, and the body of every
    /// answer to a <c>POST</c>, which is an answer of the token endpoint. A test adds it to the services of its
    /// host, where it puts a recording handler into the chain of the adapter's HTTP client.
    /// </summary>
    private sealed class ProviderCalls
    {
        internal ConcurrentQueue<string> Paths { get; } = new();

        internal ConcurrentQueue<string> TokenAnswers { get; } = new();

        internal void AddTo(IServiceCollection services)
        {
            services.AddHttpClient(name: GoogleRegistration.HttpClientName)
                    .AddHttpMessageHandler(configureHandler: () => new RecordingHandler(calls: this));
        }

        private sealed class RecordingHandler : DelegatingHandler
        {
            internal RecordingHandler(ProviderCalls calls)
            {
                _calls = calls;
            }

            /// <inheritdoc />
            protected override async Task<HttpResponseMessage> SendAsync(
                    HttpRequestMessage request,
                    CancellationToken cancellationToken)
            {
                _calls.Paths.Enqueue(item: request.RequestUri.ShouldNotBeNull().AbsolutePath);
                HttpResponseMessage response = await base.SendAsync(
                        request: request,
                        cancellationToken: cancellationToken);
                if (request.Method == HttpMethod.Post)
                {
                    await response.Content.LoadIntoBufferAsync(cancellationToken: cancellationToken);
                    _calls.TokenAnswers.Enqueue(
                            item: await response.Content.ReadAsStringAsync(cancellationToken: cancellationToken));
                }

                return response;
            }

            private readonly ProviderCalls _calls;
        }
    }

    /// <summary>
    /// One log entry of a host, whole: its category, its level, its event id and one text that holds the
    /// written message, every named value and the exception.
    /// </summary>
    private sealed class LoggedEntry
    {
        internal LoggedEntry(string category, LogLevel level, int eventId, string text)
        {
            Category = category;
            Level = level;
            EventId = eventId;
            Text = text;
        }

        internal string Category { get; }

        internal LogLevel Level { get; }

        internal int EventId { get; }

        internal string Text { get; }
    }

    /// <summary>
    /// A logger provider that keeps every entry of a host whole, so a test can look for a value that no entry
    /// may hold in the written message, in the named values and in the exception.
    /// </summary>
    private sealed class WholeLog : ILoggerProvider
    {
        /// <inheritdoc />
        public ILogger CreateLogger(string categoryName)
        {
            return new CategoryLogger(entries: _entries, category: categoryName);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _entries.Clear();
        }

        /// <summary>Gets every entry the host wrote so far, oldest first.</summary>
        internal IReadOnlyList<LoggedEntry> Entries
        {
            get { return [.. _entries]; }
        }

        /// <summary>Finds the entries the projects of the identity adapter wrote so far, oldest first.</summary>
        internal IReadOnlyList<LoggedEntry> OfTheAdapter()
        {
            return
            [
                .. _entries.Where(predicate: entry => entry.Category.StartsWith(
                        value: AdapterNamespace + ".",
                        comparisonType: StringComparison.Ordinal)),
            ];
        }

        private const string Separator = " | ";

        private readonly ConcurrentQueue<LoggedEntry> _entries = new();

        private sealed class CategoryLogger : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                    where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            public void Log<TState>(
                    LogLevel logLevel,
                    EventId eventId,
                    TState state,
                    Exception? exception,
                    Func<TState, Exception?, string> formatter)
            {
                IEnumerable<string> values = state is IEnumerable<KeyValuePair<string, object?>> pairs
                        ? pairs.Select(selector: pair => $"{pair.Key}={pair.Value}")
                        : [];
                string[] parts = [formatter(state, exception), .. values, exception?.ToString() ?? string.Empty];
                string text = string.Join(separator: Separator, value: parts);
                _entries.Enqueue(item: new LoggedEntry(
                        category: _category,
                        level: logLevel,
                        eventId: eventId.Id,
                        text: text));
            }

            internal CategoryLogger(ConcurrentQueue<LoggedEntry> entries, string category)
            {
                _entries = entries;
                _category = category;
            }

            private readonly ConcurrentQueue<LoggedEntry> _entries;
            private readonly string _category;
        }
    }
}
