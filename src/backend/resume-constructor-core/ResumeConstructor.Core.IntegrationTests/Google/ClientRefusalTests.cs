using System;
using System.Buffers.Text;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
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
/// Proofs that the client of the identity provider refuses what it must refuse, on the real host: the identity
/// port, taken from the services of a test host, against the Google stand-in of the same host, which a test asks
/// to misbehave. A test takes the state of the stand-in from the services of its host and turns one switch on,
/// so the next ID token breaks one rule: another nonce, another audience, another issuer, a lifetime that is
/// over, a key the provider does not publish, no subject, no address. Each test reads the token the stand-in
/// answered and shows that it breaks that one rule and no other. The class also proves that the verified flag is
/// read when it is a JSON string, that no request can turn a switch on, and that a sign-in at the page of the
/// stand-in writes neither the code nor the state value to a log. Every host has a test clock, and no request
/// leaves the process.
/// </summary>
public sealed class ClientRefusalTests
{
    /// <summary>
    /// Gets the name of every switch of the stand-in, read from the type of the switches, so a switch that is
    /// added later is tried by the theory too.
    /// </summary>
    public static TheoryData<string> SwitchNames
    {
        get { return [.. _switches.Select(selector: property => property.Name)]; }
    }

    /// <summary>
    /// A token that holds another nonce than the one the sign-in started with is refused: the outcome is the
    /// failed one, with no identity.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_TokenWithAnotherNonce_Fails()
    {
        await using var harness = new Harness();
        SignIn signIn = await harness.SignInAsync();
        harness.Switches.WrongNonce = true;

        IdentityOutcomeDto outcome = await harness.RedeemAsync(signIn: signIn);

        ShouldHaveFailed(outcome: outcome);
        harness.BrokenRulesOfTheToken(signIn: signIn).ShouldBe(expected: [NonceRule]);
    }

    /// <summary>A token that was made for another client is refused.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_TokenForAnotherAudience_Fails()
    {
        await using var harness = new Harness();
        SignIn signIn = await harness.SignInAsync();
        harness.Switches.WrongAudience = true;

        IdentityOutcomeDto outcome = await harness.RedeemAsync(signIn: signIn);

        ShouldHaveFailed(outcome: outcome);
        harness.BrokenRulesOfTheToken(signIn: signIn).ShouldBe(expected: [AudienceRule]);
    }

    /// <summary>A token that names another issuer than the one of the provider's configuration is refused.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_TokenOfAnotherIssuer_Fails()
    {
        await using var harness = new Harness();
        SignIn signIn = await harness.SignInAsync();
        harness.Switches.WrongIssuer = true;

        IdentityOutcomeDto outcome = await harness.RedeemAsync(signIn: signIn);

        ShouldHaveFailed(outcome: outcome);
        harness.BrokenRulesOfTheToken(signIn: signIn).ShouldBe(expected: [IssuerRule]);
    }

    /// <summary>
    /// A token whose lifetime ended an hour ago on the clock of the host, beyond the allowed skew, is refused.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_ExpiredToken_Fails()
    {
        await using var harness = new Harness();
        SignIn signIn = await harness.SignInAsync();
        harness.Switches.Expired = true;

        IdentityOutcomeDto outcome = await harness.RedeemAsync(signIn: signIn);

        ShouldHaveFailed(outcome: outcome);
        harness.BrokenRulesOfTheToken(signIn: signIn).ShouldBe(expected: [LifetimeRule]);
    }

    /// <summary>
    /// A token signed by a key the provider does not publish is refused: its key id is not in the keys document,
    /// and the client takes its keys from that document only.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_TokenSignedByAnUnpublishedKey_Fails()
    {
        await using var harness = new Harness();
        SignIn signIn = await harness.SignInAsync();
        harness.Switches.SignWithUnpublishedKey = true;

        IdentityOutcomeDto outcome = await harness.RedeemAsync(signIn: signIn);

        ShouldHaveFailed(outcome: outcome);
        harness.BrokenRulesOfTheToken(signIn: signIn).ShouldBe(expected: [KeyRule]);
        string keyId = harness.ReadTheToken().KeyId;
        string[] published = await harness.PublishedKeyIdsAsync();
        published.ShouldHaveSingleItem().ShouldBe(expected: harness.State.KeyId);
        published.Contains(value: keyId, comparer: StringComparer.Ordinal).ShouldBeFalse();
    }

    /// <summary>A token without a subject is refused: there is nobody to sign in.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_TokenWithoutASubject_Fails()
    {
        await using var harness = new Harness();
        SignIn signIn = await harness.SignInAsync();
        harness.Switches.OmitSubject = true;

        IdentityOutcomeDto outcome = await harness.RedeemAsync(signIn: signIn);

        ShouldHaveFailed(outcome: outcome);
        harness.BrokenRulesOfTheToken(signIn: signIn).ShouldBe(expected: [SubjectRule]);
    }

    /// <summary>A token without an e-mail address is refused.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_TokenWithoutAnAddress_Fails()
    {
        await using var harness = new Harness();
        SignIn signIn = await harness.SignInAsync();
        harness.Switches.OmitEmail = true;

        IdentityOutcomeDto outcome = await harness.RedeemAsync(signIn: signIn);

        ShouldHaveFailed(outcome: outcome);
        harness.BrokenRulesOfTheToken(signIn: signIn).ShouldBe(expected: [AddressRule]);
    }

    /// <summary>
    /// A provider that writes the verified flag as the JSON string <c>"true"</c> is read as one that calls the
    /// address verified.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_VerifiedFlagAsTheStringTrue_ReturnsVerified()
    {
        await using var harness = new Harness();
        SignIn signIn = await harness.SignInAsync(verified: true);
        harness.Switches.VerifiedAsString = true;

        IdentityOutcomeDto outcome = await harness.RedeemAsync(signIn: signIn);

        harness.ReadTheToken().VerifiedFlag.ShouldBe(expected: "\"true\"");
        outcome.Succeeded.ShouldBeTrue();
        outcome.Identity.ShouldNotBeNull().EmailVerified.ShouldBeTrue();
    }

    /// <summary>
    /// A provider that writes the verified flag as the JSON string <c>"false"</c> is read as one that does not
    /// call the address verified: the text is not taken for a truth value because it is there.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_VerifiedFlagAsTheStringFalse_ReturnsNotVerified()
    {
        await using var harness = new Harness();
        SignIn signIn = await harness.SignInAsync(verified: false);
        harness.Switches.VerifiedAsString = true;

        IdentityOutcomeDto outcome = await harness.RedeemAsync(signIn: signIn);

        harness.ReadTheToken().VerifiedFlag.ShouldBe(expected: "\"false\"");
        outcome.Succeeded.ShouldBeTrue();
        outcome.Identity.ShouldNotBeNull().EmailVerified.ShouldBeFalse();
    }

    /// <summary>
    /// Every refusal writes one warning of the adapter, which names the type of the exception that ended the
    /// check and nothing else. The host writes every level of every category but the request line of the
    /// framework, which stays where the settings file of the host holds it. No entry of its whole log, from its
    /// start to the refusal, holds the code, the verifier, a nonce, the state value, the subject, the address,
    /// the client secret, the access token or a part of the ID token.
    /// </summary>
    /// <param name="switchName">The name of the switch that makes the stand-in break one rule.</param>
    /// <param name="exceptionType">The full name of the type of the exception the warning names.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(nameof(StandInSwitches.WrongNonce), ProtocolNamespace + "OpenIdConnectProtocolInvalidNonceException")]
    [InlineData(nameof(StandInSwitches.WrongAudience), TokensNamespace + "SecurityTokenInvalidAudienceException")]
    [InlineData(nameof(StandInSwitches.WrongIssuer), TokensNamespace + "SecurityTokenInvalidIssuerException")]
    [InlineData(nameof(StandInSwitches.Expired), TokensNamespace + "SecurityTokenInvalidLifetimeException")]
    [InlineData(nameof(StandInSwitches.SignWithUnpublishedKey), KeyNotFoundException)]
    [InlineData(nameof(StandInSwitches.OmitSubject), ProtocolNamespace + "OpenIdConnectProtocolException")]
    [InlineData(nameof(StandInSwitches.OmitEmail), ProtocolNamespace + "OpenIdConnectProtocolException")]
    public async Task RedeemAsync_EveryRefusal_LogsOneWarningWithoutAPartOfTheToken(
            string switchName,
            string exceptionType)
    {
        await using var harness = new Harness(everyLevel: true);
        SignIn signIn = await harness.SignInAsync();
        Turn(switches: harness.Switches, switchName: switchName, on: true);

        IdentityOutcomeDto outcome = await harness.RedeemAsync(signIn: signIn);

        ShouldHaveFailed(outcome: outcome);
        LoggedEntry warning = harness.Logs.OfTheAdapter().ShouldHaveSingleItem();
        warning.Level.ShouldBe(expected: LogLevel.Warning);
        warning.EventId.ShouldBe(expected: RedeemFailedEventId);
        warning.Text.ShouldContain(expected: $": {exceptionType}{WholeLog.Separator}");
        IReadOnlyList<LoggedEntry> entries = harness.Logs.Entries;
        entries.Any(predicate: entry => entry.Level < LogLevel.Information).ShouldBeTrue();
        ShouldHoldNone(entries: entries, secrets: harness.SecretsOf(signIn: signIn));
    }

    /// <summary>
    /// No request turns a switch on. The name of a switch, in three spellings and with the value <c>true</c>,
    /// is sent as a query value of the page of the stand-in, which is what its form sends, as a query value of
    /// every call of the client, and as a form field of the token request. The next token is a good one: it
    /// breaks no rule, the redemption answers the identity, and every switch is still off.
    /// </summary>
    /// <param name="switchName">The name of the switch a request tries to set.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [MemberData(nameof(SwitchNames))]
    public async Task GetAuthorize_SwitchNameInTheQuery_ChangesNothing(string switchName)
    {
        KeyValuePair<string, string?>[] sent = SpellingsOf(switchName: switchName);
        await using var harness = new Harness(sentWithEveryCall: sent);

        SignIn signIn = await harness.SignInAsync(sentWithThePage: sent);
        IdentityOutcomeDto outcome = await harness.RedeemAsync(signIn: signIn);

        harness.BrokenRulesOfTheToken(signIn: signIn).ShouldBeEmpty();
        harness.ReadTheToken().VerifiedFlag.ShouldBe(expected: "true");
        outcome.Succeeded.ShouldBeTrue();
        outcome.Identity.ShouldNotBeNull().Subject.ShouldBe(expected: Subject);
        SwitchesThatAreOn(switches: harness.Switches).ShouldBeEmpty();
        harness.SentByTheClient.ShouldBe(expected: _callsOfOneSignIn);
    }

    /// <summary>
    /// A switch changes only the tokens that are made while it is on: a redemption fails while the switch is
    /// on, and a new sign-in on the same host succeeds after it is set back.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Redeem_AfterASwitchIsSetBack_SucceedsAgain()
    {
        await using var harness = new Harness();
        SignIn refused = await harness.SignInAsync();
        harness.Switches.WrongAudience = true;
        IdentityOutcomeDto whileOn = await harness.RedeemAsync(signIn: refused);
        harness.Switches.WrongAudience = false;
        SignIn accepted = await harness.SignInAsync();

        IdentityOutcomeDto afterwards = await harness.RedeemAsync(signIn: accepted);

        ShouldHaveFailed(outcome: whileOn);
        afterwards.Succeeded.ShouldBeTrue();
        afterwards.Identity.ShouldNotBeNull().Subject.ShouldBe(expected: Subject);
        harness.BrokenRulesOfTheToken(signIn: accepted).ShouldBeEmpty();
    }

    /// <summary>
    /// A sign-in at the page of the stand-in writes neither the code nor the state value to a log. The page
    /// answers both of its actions with a redirect to the product whose address holds the state value, and for
    /// the action continue the code too. The host writes every level of every category but one, and no entry of
    /// its whole log holds the code, a state value or the nonce. The one category is the request line of the
    /// framework, <c>Microsoft.AspNetCore.Hosting.Diagnostics</c>: it writes the whole query of every request at
    /// <c>Information</c>, also the query of the page with its state value, so the settings file of the host
    /// holds it at <c>Warning</c>, and this host keeps it there.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetAuthorize_SignInAtThePage_LogsNeitherTheCodeNorTheStateValue()
    {
        await using var harness = new Harness(everyLevel: true);

        SignIn signIn = await harness.SignInAsync();
        SignIn cancelled = await harness.SignInAsync(cancel: true);

        cancelled.Code.ShouldBe(expected: AccessDenied);
        IReadOnlyList<LoggedEntry> entries = harness.Logs.Entries;
        entries.Count(predicate: IsARedirectOfThePage).ShouldBe(expected: 2);
        entries.Any(predicate: entry => entry.Level < LogLevel.Information).ShouldBeTrue();
        Secret[] secrets =
        [
            new(name: "the code", value: signIn.Code),
            new(name: "the state value", value: signIn.Request.State),
            new(name: "the nonce", value: signIn.Request.Nonce),
            new(name: "the state value of the cancelled sign-in", value: cancelled.Request.State),
            new(name: "the nonce of the cancelled sign-in", value: cancelled.Request.Nonce),
        ];
        ShouldHoldNone(entries: entries, secrets: secrets);
    }

    private const string PublicAddress = "https://app.test";
    private const string RedirectAddress = PublicAddress + "/api/account/google/callback";
    private const string AuthorizePath = GoogleStandInRegistration.BasePath + "/authorize";
    private const string DiscoveryPath = GoogleStandInRegistration.BasePath + "/.well-known/openid-configuration";
    private const string KeysPath = GoogleStandInRegistration.BasePath + "/keys";
    private const string TokenPath = GoogleStandInRegistration.BasePath + "/token";

    /// <summary>The authority of the stand-in on a test host, which is the issuer of its tokens.</summary>
    private const string Authority = "http://localhost" + GoogleStandInRegistration.BasePath;

    /// <summary>The client id of the Development settings file, the one client the stand-in knows.</summary>
    private const string ClientId = "resume-constructor-local";

    /// <summary>The client secret of the Development settings file, a value of the local run only.</summary>
    private const string ClientSecret = "local-stand-in-not-a-secret";

    private const string Email = "grace@example.test";
    private const string Subject = "subject-of-the-refusals-0001";
    private const string AccessDenied = "access_denied";
    private const string True = "true";

    private const string NonceRule = "nonce";
    private const string AudienceRule = "audience";
    private const string IssuerRule = "issuer";
    private const string LifetimeRule = "lifetime";
    private const string KeyRule = "signing key";
    private const string SubjectRule = "subject";
    private const string AddressRule = "address";

    private const string TokensNamespace = "Microsoft.IdentityModel.Tokens.";
    private const string ProtocolNamespace = "Microsoft.IdentityModel.Protocols.OpenIdConnect.";

    /// <summary>
    /// The exception of a token signed with a key the provider does not publish. It has a name of its own so
    /// that its row of the theory stays on one line, the form in which the test name check reads an attribute.
    /// </summary>
    private const string KeyNotFoundException = TokensNamespace + "SecurityTokenSignatureKeyNotFoundException";

    private const string AdapterNamespace = "ResumeConstructor.Core.Integration.Google";
    private const string RequestLogCategory = "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware";
    private const string EveryLevel = "Trace";
    private const int RedeemFailedEventId = 6001;

    /// <summary>
    /// The log levels a host of this class raises to <c>Trace</c> to write every level: the default level and
    /// the routing category, which the settings file of the host names. The request line of the framework stays
    /// where the settings file holds it, because it writes the query of every request.
    /// </summary>
    private static readonly string[] _levelSettings =
    [
        "Logging:LogLevel:Default",
        "Logging:LogLevel:Microsoft.AspNetCore.Routing",
    ];

    /// <summary>
    /// What the client asks of its provider for one sign-in on a new host: the discovery document, the keys and
    /// one exchange of a code.
    /// </summary>
    private static readonly string[] _callsOfOneSignIn = [DiscoveryPath, KeysPath, TokenPath];

    private static readonly PropertyInfo[] _switches =
    [
        .. typeof(StandInSwitches)
                .GetProperties(bindingAttr: BindingFlags.Instance | BindingFlags.NonPublic)
                .Where(predicate: property => property.PropertyType == typeof(bool)),
    ];

    private static readonly DateTimeOffset _start = new(
            year: 2026,
            month: 12,
            day: 31,
            hour: 12,
            minute: 0,
            second: 0,
            offset: TimeSpan.Zero);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static void ShouldHaveFailed(IdentityOutcomeDto outcome)
    {
        outcome.Succeeded.ShouldBeFalse();
        outcome.Identity.ShouldBeNull();
    }

    private static void Turn(StandInSwitches switches, string switchName, bool on)
    {
        PropertyInfo property = _switches.Single(predicate: candidate => string.Equals(
                a: candidate.Name,
                b: switchName,
                comparisonType: StringComparison.Ordinal));
        property.SetValue(obj: switches, value: on);
    }

    private static string[] SwitchesThatAreOn(StandInSwitches switches)
    {
        return
        [
            .. _switches.Where(predicate: property => property.GetValue(obj: switches) is true)
                    .Select(selector: property => property.Name),
        ];
    }

    /// <summary>
    /// The name of a switch as a request could spell it, each with the value <c>true</c>: as the member is
    /// written, with a small first letter, and in small letters with underscores.
    /// </summary>
    private static KeyValuePair<string, string?>[] SpellingsOf(string switchName)
    {
        string camel = char.ToLowerInvariant(c: switchName[0]) + switchName[1..];
        string snake = string.Concat(values: camel.Select(selector: letter => char.IsUpper(c: letter)
                ? "_" + char.ToLowerInvariant(c: letter)
                : letter.ToString()));
        return
        [
            new(key: switchName, value: True),
            new(key: camel, value: True),
            new(key: snake, value: True),
        ];
    }

    private static bool IsARedirectOfThePage(LoggedEntry entry)
    {
        return string.Equals(a: entry.Category, b: RequestLogCategory, comparisonType: StringComparison.Ordinal)
                && entry.Text.Contains(value: $"Path={AuthorizePath}", comparisonType: StringComparison.Ordinal)
                && entry.Text.Contains(value: "StatusCode=302", comparisonType: StringComparison.Ordinal);
    }

    private static void ShouldHoldNone(IReadOnlyList<LoggedEntry> entries, IReadOnlyList<Secret> secrets)
    {
        secrets.ShouldAllBe(elementPredicate: secret => secret.Value.Length > 0);
        string[] found =
        [
            .. secrets.SelectMany(selector: secret => entries
                    .Where(predicate: entry => entry.Text.Contains(
                            value: secret.Value,
                            comparisonType: StringComparison.Ordinal))
                    .Select(selector: entry => $"{secret.Name} in {entry.Describe()}")),
        ];
        found.ShouldBeEmpty();
    }

    /// <summary>
    /// One test host with what the tests of this class share: a test clock, the whole log, the calls of the
    /// client to its provider, and the steps of a sign-in. The host is started by the first step that needs it.
    /// </summary>
    private sealed class Harness : IAsyncDisposable
    {
        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            await Host.DisposeAsync();
            await _shared.DisposeAsync();
            Logs.Dispose();
        }

        /// <summary>Initializes a new instance of the <see cref="Harness"/> class.</summary>
        /// <param name="everyLevel">Whether the host writes every level of its log.</param>
        /// <param name="sentWithEveryCall">
        /// Values that are added to every call of the client to its provider, as query values and, for a form,
        /// as form fields; or nothing.
        /// </param>
        internal Harness(
                bool everyLevel = false,
                IReadOnlyList<KeyValuePair<string, string?>>? sentWithEveryCall = null)
        {
            _sentWithEveryCall = sentWithEveryCall ?? [];
            _shared = new ResumeApiFactory(testServices: AddTestServices);
            Host = _shared.WithWebHostBuilder(configuration: builder =>
            {
                foreach (string setting in everyLevel ? _levelSettings : [])
                {
                    builder.UseSetting(key: setting, value: EveryLevel);
                }
            });
        }

        internal TestClock Clock { get; } = new(now: _start);

        internal WholeLog Logs { get; } = new();

        internal WebApplicationFactory<Program> Host { get; }

        internal StandInState State
        {
            get { return Host.Services.GetRequiredService<StandInState>(); }
        }

        internal StandInSwitches Switches
        {
            get { return State.Switches; }
        }

        /// <summary>Gets the paths the client asked of its provider so far, oldest first.</summary>
        internal IReadOnlyList<string> SentByTheClient
        {
            get { return [.. _paths]; }
        }

        /// <summary>
        /// Starts a sign-in through the port and sends the form of the page of the stand-in as a browser would.
        /// The sign-in holds what the port answered and the code of the redirect, or for the button cancel the
        /// error of the redirect.
        /// </summary>
        internal async Task<SignIn> SignInAsync(
                bool verified = true,
                bool cancel = false,
                IReadOnlyList<KeyValuePair<string, string?>>? sentWithThePage = null)
        {
            IdentityRequestDto? started = await Provider.StartAsync(
                    redirectAddress: RedirectAddress,
                    cancellationToken: Token);
            IdentityRequestDto request = started.ShouldNotBeNull();
            using HttpClient client = NewClient();

            Uri redirect = await StandInPage.SubmitAsync(
                    client: client,
                    address: QueryHelpers.AddQueryString(uri: request.Address, queryString: sentWithThePage ?? []),
                    email: Email,
                    verified: verified,
                    subject: Subject,
                    cancel: cancel);

            redirect.GetLeftPart(part: UriPartial.Path).ShouldBe(expected: RedirectAddress);
            Dictionary<string, StringValues> returned = QueryHelpers.ParseQuery(queryString: redirect.Query);
            returned["state"].ToString().ShouldBe(expected: request.State);
            string code = returned[cancel ? "error" : "code"].ToString();
            code.ShouldNotBeNullOrWhiteSpace();
            return new SignIn(request: request, code: code);
        }

        internal Task<IdentityOutcomeDto> RedeemAsync(SignIn signIn)
        {
            var redemption = new IdentityRedemptionDto(
                    code: signIn.Code,
                    redirectAddress: RedirectAddress,
                    nonce: signIn.Request.Nonce,
                    codeVerifier: signIn.Request.CodeVerifier);
            return Provider.RedeemAsync(redemption: redemption, cancellationToken: Token);
        }

        /// <summary>Reads the newest answer of the token endpoint that holds an ID token.</summary>
        internal AnsweredToken ReadTheToken()
        {
            return new AnsweredToken(answer: _tokenAnswers.Last());
        }

        /// <summary>
        /// Names the rules the newest ID token breaks: a nonce that is not the one of the sign-in, an audience
        /// that is not the client, an issuer that is not the authority, a lifetime that is over on the clock of
        /// the host, a key id that is not the one the stand-in publishes, and a subject or an address that is
        /// not the one typed into the page.
        /// </summary>
        internal string[] BrokenRulesOfTheToken(SignIn signIn)
        {
            AnsweredToken token = ReadTheToken();
            KeyValuePair<string, bool>[] rules =
            [
                new(key: NonceRule, value: token.Has(claim: "nonce", value: signIn.Request.Nonce)),
                new(key: AudienceRule, value: token.Has(claim: "aud", value: ClientId)),
                new(key: IssuerRule, value: token.Has(claim: "iss", value: Authority)),
                new(key: LifetimeRule, value: token.ExpiresAt > Clock.GetUtcNow().ToUnixTimeSeconds()),
                new(key: KeyRule, value: string.Equals(
                        a: token.KeyId,
                        b: State.KeyId,
                        comparisonType: StringComparison.Ordinal)),
                new(key: SubjectRule, value: token.Has(claim: "sub", value: Subject)),
                new(key: AddressRule, value: token.Has(claim: "email", value: Email)),
            ];
            return [.. rules.Where(predicate: rule => !rule.Value).Select(selector: rule => rule.Key)];
        }

        /// <summary>Reads the key ids of the keys document of the stand-in, over HTTP.</summary>
        internal async Task<string[]> PublishedKeyIdsAsync()
        {
            using HttpClient client = NewClient();
            string document = await client.GetStringAsync(requestUri: KeysPath, cancellationToken: Token);
            JsonArray keys = JsonNode.Parse(json: document).ShouldNotBeNull()["keys"].ShouldNotBeNull().AsArray();
            return [.. keys.Select(selector: key => key.ShouldNotBeNull()["kid"].ShouldNotBeNull().GetValue<string>())];
        }

        /// <summary>
        /// The values no log entry may hold after a redemption, each with the name a failed test calls it by:
        /// what the sign-in used, and what the provider answered, the ID token in its three parts.
        /// </summary>
        internal Secret[] SecretsOf(SignIn signIn)
        {
            AnsweredToken token = ReadTheToken();
            return
            [
                new(name: "the code", value: signIn.Code),
                new(name: "the verifier", value: signIn.Request.CodeVerifier),
                new(name: "the nonce", value: signIn.Request.Nonce),
                new(name: "the state value", value: signIn.Request.State),
                new(name: "the subject", value: Subject),
                new(name: "the address", value: Email),
                new(name: "the client secret", value: ClientSecret),
                new(name: "the access token", value: token.AccessToken),
                .. token.Parts.Select(selector: part => new Secret(name: "a part of the ID token", value: part)),
            ];
        }

        private readonly ConcurrentQueue<string> _paths = new();
        private readonly ConcurrentQueue<string> _tokenAnswers = new();
        private readonly IReadOnlyList<KeyValuePair<string, string?>> _sentWithEveryCall;
        private readonly ResumeApiFactory _shared;

        /// <summary>Gets the identity port of the host, which starts the host when it is first taken.</summary>
        private IIdentityProvider Provider
        {
            get { return Host.Services.GetService<IIdentityProvider>().ShouldNotBeNull(); }
        }

        private void AddTestServices(IServiceCollection services)
        {
            services.AddSingleton<TimeProvider>(implementationInstance: Clock);
            services.AddSingleton<ILoggerProvider>(implementationInstance: Logs);
            services.AddHttpClient(name: GoogleRegistration.HttpClientName)
                    .AddHttpMessageHandler(configureHandler: () => new CallsOfTheClient(harness: this));
        }

        private HttpClient NewClient()
        {
            return Host.CreateClient(options: new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        }

        /// <summary>
        /// A handler in the chain of the client of the identity adapter. It adds the values of the harness to
        /// every call, as query values and as fields of a form, and it records the path of every call and the
        /// body of every answer that holds an ID token.
        /// </summary>
        private sealed class CallsOfTheClient : DelegatingHandler
        {
            internal CallsOfTheClient(Harness harness)
            {
                _harness = harness;
            }

            /// <inheritdoc />
            protected override async Task<HttpResponseMessage> SendAsync(
                    HttpRequestMessage request,
                    CancellationToken cancellationToken)
            {
                Uri address = request.RequestUri.ShouldNotBeNull();
                _harness._paths.Enqueue(item: address.AbsolutePath);
                IReadOnlyList<KeyValuePair<string, string?>> added = _harness._sentWithEveryCall;
                request.RequestUri = new Uri(
                        uriString: QueryHelpers.AddQueryString(uri: address.AbsoluteUri, queryString: added));
                if (request.Content is HttpContent sent && added.Count > 0)
                {
                    string form = await sent.ReadAsStringAsync(cancellationToken: cancellationToken);
                    string fields = QueryHelpers.AddQueryString(uri: string.Empty, queryString: added)[1..];
                    request.Content = new StringContent(
                            content: $"{form}&{fields}",
                            encoding: Encoding.ASCII,
                            mediaType: FormContentType);
                    sent.Dispose();
                }

                HttpResponseMessage response = await base.SendAsync(
                        request: request,
                        cancellationToken: cancellationToken);
                if (request.Method == HttpMethod.Post && response.IsSuccessStatusCode)
                {
                    await response.Content.LoadIntoBufferAsync(cancellationToken: cancellationToken);
                    _harness._tokenAnswers.Enqueue(
                            item: await response.Content.ReadAsStringAsync(cancellationToken: cancellationToken));
                }

                return response;
            }

            private const string FormContentType = "application/x-www-form-urlencoded";

            private readonly Harness _harness;
        }
    }

    /// <summary>
    /// One sign-in at the stand-in: what the port answered at its start, and the code the stand-in gave the
    /// browser, or the error it gave for the button cancel.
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
    }

    /// <summary>
    /// One answer of the token endpoint, read without a check: the access token, and the ID token in its three
    /// parts with its header and its payload as JSON.
    /// </summary>
    private sealed class AnsweredToken
    {
        internal AnsweredToken(string answer)
        {
            JsonObject tokens = JsonNode.Parse(json: answer).ShouldNotBeNull().AsObject();
            AccessToken = tokens["access_token"].ShouldNotBeNull().GetValue<string>();
            Parts = tokens["id_token"].ShouldNotBeNull().GetValue<string>().Split(separator: '.');
            Parts.Length.ShouldBe(expected: PartCount);
            _header = JsonOf(part: Parts[0]);
            _payload = JsonOf(part: Parts[1]);
        }

        internal string AccessToken { get; }

        internal string[] Parts { get; }

        internal string KeyId
        {
            get { return _header["kid"].ShouldNotBeNull().GetValue<string>(); }
        }

        /// <summary>Gets the end of the lifetime of the token, in seconds since the epoch.</summary>
        internal long ExpiresAt
        {
            get { return _payload["exp"].ShouldNotBeNull().GetValue<long>(); }
        }

        /// <summary>Gets the verified flag as the JSON text the token holds, so a string keeps its quotes.</summary>
        internal string VerifiedFlag
        {
            get { return _payload["email_verified"].ShouldNotBeNull().ToJsonString(); }
        }

        /// <summary>Says whether a claim of the payload is a JSON string with the given value.</summary>
        internal bool Has(string claim, string value)
        {
            return _payload[claim] is JsonNode node
                    && node.GetValueKind() == JsonValueKind.String
                    && string.Equals(a: node.GetValue<string>(), b: value, comparisonType: StringComparison.Ordinal);
        }

        private const int PartCount = 3;

        private readonly JsonObject _header;
        private readonly JsonObject _payload;

        private static JsonObject JsonOf(string part)
        {
            byte[] json = Base64Url.DecodeFromChars(source: part);
            return JsonNode.Parse(utf8Json: json).ShouldNotBeNull().AsObject();
        }
    }

    /// <summary>A value that no log entry may hold, with the name a failed test calls it by.</summary>
    private sealed class Secret
    {
        internal Secret(string name, string value)
        {
            Name = name;
            Value = value;
        }

        internal string Name { get; }

        internal string Value { get; }
    }

    /// <summary>
    /// One log entry of a host, whole: its category, its level, its event id and one text that holds the
    /// written message, every named value, the exception and the values of the scopes around it.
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

        /// <summary>Names the entry without its text, so a failed test prints no secret.</summary>
        internal string Describe()
        {
            return $"{Category} (level {Level}, event {EventId})";
        }
    }

    /// <summary>
    /// A logger provider that keeps every entry of a host whole, at every level. It takes the scopes of the
    /// host, so the values of the scopes around an entry are part of its text, as a log that writes scopes
    /// would hold them.
    /// </summary>
    private sealed class WholeLog : ILoggerProvider, ISupportExternalScope
    {
        /// <inheritdoc />
        public ILogger CreateLogger(string categoryName)
        {
            return new CategoryLogger(owner: this, category: categoryName);
        }

        /// <inheritdoc />
        public void SetScopeProvider(IExternalScopeProvider scopeProvider)
        {
            _scopes = scopeProvider;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _entries.Clear();
        }

        /// <summary>The text between two parts of the text of an entry.</summary>
        internal const string Separator = " | ";

        /// <summary>Gets every entry the host wrote so far, oldest first.</summary>
        internal IReadOnlyList<LoggedEntry> Entries
        {
            get { return [.. _entries]; }
        }

        /// <summary>Finds the entries the project of the identity adapter wrote so far, oldest first.</summary>
        internal IReadOnlyList<LoggedEntry> OfTheAdapter()
        {
            return
            [
                .. _entries.Where(predicate: entry => entry.Category.StartsWith(
                        value: AdapterNamespace + ".",
                        comparisonType: StringComparison.Ordinal)),
            ];
        }

        private readonly ConcurrentQueue<LoggedEntry> _entries = new();
        private IExternalScopeProvider? _scopes;

        private static void AppendValues(StringBuilder text, object? state)
        {
            if (state is not IEnumerable<KeyValuePair<string, object?>> pairs)
            {
                text.Append(value: Separator).Append(value: state);
                return;
            }

            foreach (KeyValuePair<string, object?> pair in pairs)
            {
                text.Append(value: Separator)
                        .Append(value: pair.Key)
                        .Append(value: '=')
                        .Append(value: Convert.ToString(value: pair.Value, provider: CultureInfo.InvariantCulture));
            }
        }

        private void Add<TState>(
                string category,
                LogLevel level,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
        {
            var text = new StringBuilder();
            text.Append(value: formatter(state, exception));
            AppendValues(text: text, state: state);
            text.Append(value: Separator).Append(value: exception);
            _scopes?.ForEachScope(
                    callback: static (scope, builder) => AppendValues(text: builder, state: scope),
                    state: text);
            _entries.Enqueue(item: new LoggedEntry(
                    category: category,
                    level: level,
                    eventId: eventId.Id,
                    text: text.ToString()));
        }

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
                _owner.Add(
                        category: _category,
                        level: logLevel,
                        eventId: eventId,
                        state: state,
                        exception: exception,
                        formatter: formatter);
            }

            internal CategoryLogger(WholeLog owner, string category)
            {
                _owner = owner;
                _category = category;
            }

            private readonly WholeLog _owner;
            private readonly string _category;
        }
    }
}
