using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using ResumeConstructor.Core.Integration.Abstractions.Identity;
using ResumeConstructor.Core.Integration.GoogleStandIn;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Proofs of the cache that holds the configuration of the identity provider, on the real host and on a test
/// clock: the identity port, taken from the services of a test host, against the Google stand-in of the same
/// host. The stand-in and the client read the one clock of the host, so a test that moves the clock moves both,
/// and no test waits. A test changes the signing key of the stand-in, or makes its documents unavailable,
/// through the state it takes from the services of its host, and reads from the same state how many discovery
/// documents and keys documents the stand-in served. The cache loads again for a key id it does not hold, once
/// the last load is older than thirty seconds, and again after twelve hours; inside thirty seconds it asks
/// nothing; and a load that fails keeps what it had, and holds for thirty seconds also when it had nothing.
/// </summary>
public sealed class KeyRolloverTests
{
    /// <summary>
    /// After the provider changed its signing key, a token of the new key is accepted once the last load is
    /// older than thirty seconds: the client loads the keys one more time and finds the new key. A second
    /// change of the key on the same host, thirty seconds later, is followed in the same way.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_AfterAKeyRolloverAndThirtySeconds_AcceptsTheNewKey()
    {
        await using var harness = new Harness();
        IdentityOutcomeDto before = await harness.SignInAndRedeemAsync();
        string firstKeyId = harness.State.KeyId;
        int served = harness.State.KeySetsServed;

        harness.State.RollKey();
        harness.Clock.Advance(by: _pastTheLeastReloadTime);
        IdentityOutcomeDto afterTheFirst = await harness.SignInAndRedeemAsync();
        int servedAfterTheFirst = harness.State.KeySetsServed;
        string secondKeyId = harness.State.KeyId;
        harness.State.RollKey();
        harness.Clock.Advance(by: _pastTheLeastReloadTime);
        IdentityOutcomeDto afterTheSecond = await harness.SignInAndRedeemAsync();

        ShouldHaveSucceeded(outcome: before);
        ShouldHaveSucceeded(outcome: afterTheFirst);
        ShouldHaveSucceeded(outcome: afterTheSecond);
        string[] keyIds = [firstKeyId, secondKeyId, harness.State.KeyId];
        keyIds.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: keyIds.Length);
        (servedAfterTheFirst - served).ShouldBe(expected: 1);
        (harness.State.KeySetsServed - servedAfterTheFirst).ShouldBe(expected: 1);
    }

    /// <summary>
    /// A token with a key id the client does not hold is refused without a call to the provider while the last
    /// load is younger than thirty seconds: the stand-in serves no document more.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_UnknownKeyInsideThirtySeconds_FailsWithoutACall()
    {
        await using var harness = new Harness();
        IdentityOutcomeDto before = await harness.SignInAndRedeemAsync();
        int configurations = harness.State.ConfigurationsServed;
        int keySets = harness.State.KeySetsServed;
        harness.State.RollKey();
        harness.Clock.Advance(by: _justInsideTheLeastReloadTime);

        IdentityOutcomeDto outcome = await harness.SignInAndRedeemAsync();

        ShouldHaveSucceeded(outcome: before);
        ShouldHaveFailed(outcome: outcome);
        harness.State.ConfigurationsServed.ShouldBe(expected: configurations);
        harness.State.KeySetsServed.ShouldBe(expected: keySets);
    }

    /// <summary>
    /// A stream of tokens with a key id the provider does not publish never makes the host call the provider
    /// for each one. The first of them, past thirty seconds after the last load, makes the client load the
    /// documents once; every other one inside the next thirty seconds is refused without a call.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_ManyUnknownKeysInsideThirtySeconds_CallTheProviderAtMostOnce()
    {
        await using var harness = new Harness();
        IdentityOutcomeDto before = await harness.SignInAndRedeemAsync();
        int configurations = harness.State.ConfigurationsServed;
        int keySets = harness.State.KeySetsServed;
        harness.Clock.Advance(by: _pastTheLeastReloadTime);
        harness.State.Switches.SignWithUnpublishedKey = true;

        var outcomes = new List<IdentityOutcomeDto>();
        for (int token = 0; token < ManyTokens; token++)
        {
            outcomes.Add(item: await harness.SignInAndRedeemAsync());
            harness.Clock.Advance(by: _oneSecond);
        }

        ShouldHaveSucceeded(outcome: before);
        outcomes.Count.ShouldBe(expected: ManyTokens);
        outcomes.Where(predicate: outcome => outcome.Succeeded || outcome.Identity is not null).ShouldBeEmpty();
        (harness.State.ConfigurationsServed - configurations).ShouldBe(expected: 1);
        (harness.State.KeySetsServed - keySets).ShouldBe(expected: 1);
    }

    /// <summary>
    /// The configuration is kept for twelve hours and then loaded again: a minute before that time a sign-in
    /// asks the provider for no document, and a minute after it the client loads the discovery document and
    /// the keys once more.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_AfterTwelveHours_LoadsTheConfigurationAgain()
    {
        await using var harness = new Harness();
        IdentityOutcomeDto first = await harness.SignInAndRedeemAsync();
        int configurations = harness.State.ConfigurationsServed;
        int keySets = harness.State.KeySetsServed;

        harness.Clock.Advance(by: _aMinuteLessThanTheGreatestAge);
        IdentityOutcomeDto inside = await harness.SignInAndRedeemAsync();
        int configurationsInside = harness.State.ConfigurationsServed;
        int keySetsInside = harness.State.KeySetsServed;
        harness.Clock.Advance(by: _twoMinutes);
        IdentityOutcomeDto after = await harness.SignInAndRedeemAsync();

        ShouldHaveSucceeded(outcome: first);
        ShouldHaveSucceeded(outcome: inside);
        ShouldHaveSucceeded(outcome: after);
        configurationsInside.ShouldBe(expected: configurations);
        keySetsInside.ShouldBe(expected: keySets);
        (harness.State.ConfigurationsServed - configurations).ShouldBe(expected: 1);
        (harness.State.KeySetsServed - keySets).ShouldBe(expected: 1);
    }

    /// <summary>
    /// A reload that fails keeps the old configuration. After twelve hours the provider answers no document:
    /// the client tries to load, writes one warning that the load failed, and a sign-in whose token is signed
    /// by the key it still holds succeeds.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RedeemAsync_ReloadFails_KeepsTheOldConfiguration()
    {
        await using var harness = new Harness();
        IdentityOutcomeDto first = await harness.SignInAndRedeemAsync();
        int configurations = harness.State.ConfigurationsServed;
        int keySets = harness.State.KeySetsServed;
        harness.State.Switches.DiscoveryUnavailable = true;
        harness.Clock.Advance(by: _pastTheGreatestAge);

        IdentityOutcomeDto outcome = await harness.SignInAndRedeemAsync();

        ShouldHaveSucceeded(outcome: first);
        ShouldHaveSucceeded(outcome: outcome);
        CapturedLogEntry warning = harness.Logs.InNamespace(rootNamespace: AdapterNamespace).ShouldHaveSingleItem();
        warning.Level.ShouldBe(expected: LogLevel.Warning);
        warning.EventId.ShouldBe(expected: ConfigurationLoadFailedEventId);
        harness.State.ConfigurationsServed.ShouldBe(expected: configurations);
        harness.State.KeySetsServed.ShouldBe(expected: keySets);
    }

    /// <summary>
    /// A provider that cannot be reached when the host starts gives no address, and the host recovers by
    /// itself. The state of the stand-in has the switch on before the host starts, so every load of the host,
    /// also one it makes at its start, finds no document: a start of a sign-in answers nothing. After the
    /// switch is off, the next start of a sign-in loads the documents and answers an address.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task StartAsync_DiscoveryUnavailableFromTheStart_ReturnsNullAndRecoversLater()
    {
        using var state = new StandInState();
        state.Switches.DiscoveryUnavailable = true;
        await using var harness = new Harness(state: state);

        IdentityRequestDto? whileUnavailable = await harness.StartAsync();
        int servedWhileUnavailable = state.ConfigurationsServed + state.KeySetsServed;
        state.Switches.DiscoveryUnavailable = false;
        harness.Clock.Advance(by: _pastTheLeastReloadTime);
        IdentityRequestDto? afterwards = await harness.StartAsync();

        harness.State.ShouldBeSameAs(expected: state);
        whileUnavailable.ShouldBeNull();
        servedWhileUnavailable.ShouldBe(expected: 0);
        afterwards.ShouldNotBeNull().Address.ShouldStartWith(expected: AuthorizeEndpoint);
        state.ConfigurationsServed.ShouldBe(expected: 1);
        state.KeySetsServed.ShouldBe(expected: 1);
    }

    /// <summary>
    /// While no document was ever loaded, a failed load holds for thirty seconds too: many starts of a sign-in
    /// at the same moment, and more of them some seconds later, all answer nothing at once. The provider is
    /// asked once, when the host starts, and the log holds one warning. Past thirty seconds the next start asks
    /// again.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task StartAsync_ManyStartsAfterAFailedFirstLoad_AskTheProviderOnce()
    {
        using var state = new StandInState();
        state.Switches.DiscoveryUnavailable = true;
        await using var harness = new Harness(state: state);

        IdentityRequestDto?[] together =
                await Task.WhenAll(
                        tasks: Enumerable.Range(start: 0, count: ManyStarts)
                                .Select(selector: _ => harness.StartAsync()));
        harness.Clock.Advance(by: _justInsideTheLeastReloadTime);
        IdentityRequestDto? inside = await harness.StartAsync();
        int failedLoadsInside = harness.FailedLoads;
        harness.Clock.Advance(by: _pastTheLeastReloadTime);
        IdentityRequestDto? after = await harness.StartAsync();

        together.ShouldAllBe(elementPredicate: request => request == null);
        inside.ShouldBeNull();
        after.ShouldBeNull();
        failedLoadsInside.ShouldBe(expected: 1);
        harness.FailedLoads.ShouldBe(expected: 2);
    }

    private const string PublicAddress = "https://app.test";
    private const string RedirectAddress = PublicAddress + "/api/account/google/callback";
    private const string AuthorizeEndpoint = PublicAddress + GoogleStandInRegistration.BasePath + "/authorize";
    private const string Email = "katherine@example.test";
    private const string Subject = "subject-of-the-rollover-0001";
    private const string AdapterNamespace = "ResumeConstructor.Core.Integration.Google";
    private const int ConfigurationLoadFailedEventId = 6000;
    private const int ManyTokens = 5;
    private const int ManyStarts = 10;

    private static readonly DateTimeOffset _start = new(
            year: 2026,
            month: 12,
            day: 31,
            hour: 12,
            minute: 0,
            second: 0,
            offset: TimeSpan.Zero);

    /// <summary>The least time between two loads for an unknown key id is thirty seconds.</summary>
    private static readonly TimeSpan _pastTheLeastReloadTime = TimeSpan.FromSeconds(seconds: 31);
    private static readonly TimeSpan _justInsideTheLeastReloadTime = TimeSpan.FromSeconds(seconds: 29);
    private static readonly TimeSpan _oneSecond = TimeSpan.FromSeconds(seconds: 1);

    /// <summary>The greatest age of a kept configuration is twelve hours.</summary>
    private static readonly TimeSpan _aMinuteLessThanTheGreatestAge = new(hours: 11, minutes: 59, seconds: 0);
    private static readonly TimeSpan _twoMinutes = TimeSpan.FromMinutes(minutes: 2);
    private static readonly TimeSpan _pastTheGreatestAge = new(hours: 12, minutes: 1, seconds: 0);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static void ShouldHaveSucceeded(IdentityOutcomeDto outcome)
    {
        outcome.Succeeded.ShouldBeTrue();
        outcome.Identity.ShouldNotBeNull().Subject.ShouldBe(expected: Subject);
    }

    private static void ShouldHaveFailed(IdentityOutcomeDto outcome)
    {
        outcome.Succeeded.ShouldBeFalse();
        outcome.Identity.ShouldBeNull();
    }

    /// <summary>
    /// One test host on a test clock, with the log of the host, and the steps of a sign-in through the identity
    /// port and the page of the stand-in. The host is started by the first step that needs it.
    /// </summary>
    private sealed class Harness : IAsyncDisposable
    {
        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            await _host.DisposeAsync();
            Logs.Dispose();
        }

        /// <summary>Initializes a new instance of the <see cref="Harness"/> class.</summary>
        /// <param name="state">
        /// The state the stand-in of the host uses, set by the test before the host starts; or nothing to let
        /// the host make its own.
        /// </param>
        internal Harness(StandInState? state = null)
        {
            _host = new ResumeApiFactory(testServices: services =>
            {
                services.AddSingleton<TimeProvider>(implementationInstance: Clock);
                services.AddSingleton<ILoggerProvider>(implementationInstance: Logs);
                if (state is not null)
                {
                    services.AddSingleton(implementationInstance: state);
                }
            });
        }

        internal TestClock Clock { get; } = new(now: _start, timersRun: false);

        internal CapturedLogs Logs { get; } = new();

        /// <summary>Gets the number of warnings of the client about a load that failed.</summary>
        internal int FailedLoads
        {
            get
            {
                return Logs.InNamespace(rootNamespace: AdapterNamespace)
                        .Count(predicate: entry => entry.EventId == ConfigurationLoadFailedEventId);
            }
        }

        /// <summary>Gets the state of the stand-in of the host, which holds its switches and its counters.</summary>
        internal StandInState State
        {
            get { return _host.Services.GetRequiredService<StandInState>(); }
        }

        /// <summary>Starts a sign-in through the port, which starts the host when it is first called.</summary>
        internal Task<IdentityRequestDto?> StartAsync()
        {
            IIdentityProvider provider = _host.Services.GetService<IIdentityProvider>().ShouldNotBeNull();
            return provider.StartAsync(redirectAddress: RedirectAddress, cancellationToken: Token);
        }

        /// <summary>
        /// Runs one sign-in: starts it through the port, sends the form of the page of the stand-in as a
        /// browser would, and redeems the code of the redirect through the port.
        /// </summary>
        internal async Task<IdentityOutcomeDto> SignInAndRedeemAsync()
        {
            IdentityRequestDto request = (await StartAsync()).ShouldNotBeNull();
            using HttpClient client = _host.CreateClient(
                    options: new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
            Uri redirect = await StandInPage.SubmitAsync(
                    client: client,
                    address: request.Address,
                    email: Email,
                    subject: Subject);
            Dictionary<string, StringValues> returned = QueryHelpers.ParseQuery(queryString: redirect.Query);
            string code = returned["code"].ToString();
            code.ShouldNotBeNullOrWhiteSpace();

            IIdentityProvider provider = _host.Services.GetService<IIdentityProvider>().ShouldNotBeNull();
            var redemption = new IdentityRedemptionDto(
                    code: code,
                    redirectAddress: RedirectAddress,
                    nonce: request.Nonce,
                    codeVerifier: request.CodeVerifier);
            return await provider.RedeemAsync(redemption: redemption, cancellationToken: Token);
        }

        private readonly ResumeApiFactory _host;
    }
}
