using System;
using System.Buffers.Text;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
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
/// path, which is a provider that cannot be reached.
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
    /// the discovery document of its authority and gets <c>404</c>: the request log of the host holds that one
    /// request, so the call stayed in the process. The port answers <see langword="null"/>, and the adapter
    /// writes one warning that names the type of the exception and nothing of the request.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task StartAsync_ProviderNotReachable_ReturnsNull()
    {
        using var logs = new WholeLog();
        await using var host = new ResumeApiFactory(
                environment: Environments.Production,
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: logs));
        IIdentityProvider provider = PortOf(host: host);

        IdentityRequestDto? request = await provider.StartAsync(
                redirectAddress: RedirectAddress,
                cancellationToken: Token);

        request.ShouldBeNull();
        LoggedEntry warning = logs.OfTheAdapter().ShouldHaveSingleItem();
        warning.Level.ShouldBe(expected: LogLevel.Warning);
        warning.EventId.ShouldBe(expected: ConfigurationLoadFailedEventId);
        warning.Text.ShouldContain(expected: typeof(HttpRequestException).FullName.ShouldNotBeNull());
        warning.Text.ShouldNotContain(expected: RedirectAddress);
        warning.Text.ShouldNotContain(expected: "http", caseSensitivity: Case.Sensitive);
        LoggedEntry asked = logs.InCategory(category: RequestLogCategory).ShouldHaveSingleItem();
        asked.Text.ShouldContain(expected: "Path=/.well-known/openid-configuration");
        asked.Text.ShouldContain(expected: "StatusCode=404");
    }

    /// <summary>
    /// The discovery document is read once and kept: several starts on one host ask the stand-in for the
    /// document one time, and for its keys one time.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task StartAsync_ManyCalls_LoadsTheDocumentOnce()
    {
        var asked = new ConcurrentQueue<string>();
        await using var host = new ResumeApiFactory(testServices: services => services
                .AddHttpClient(name: GoogleRegistration.HttpClientName)
                .AddHttpMessageHandler(configureHandler: () => new RecordingHandler(asked: asked)));
        IIdentityProvider provider = PortOf(host: host);

        for (int call = 0; call < ManyCalls; call++)
        {
            _ = await StartAsync(provider: provider);
        }

        asked.ShouldBe(expected: [DiscoveryPath, KeysPath]);
    }

    private const string PublicAddress = "https://app.test";
    private const string RedirectAddress = PublicAddress + "/api/account/google/callback";
    private const string AuthorizeEndpoint = PublicAddress + GoogleStandInRegistration.BasePath + "/authorize";
    private const string DiscoveryPath = GoogleStandInRegistration.BasePath + "/.well-known/openid-configuration";
    private const string KeysPath = GoogleStandInRegistration.BasePath + "/keys";

    /// <summary>The client id of the Development settings file, the one client the stand-in knows.</summary>
    private const string ClientId = "resume-constructor-local";

    private const string AdapterNamespace = "ResumeConstructor.Core.Integration.Google";
    private const string RequestLogCategory = "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware";
    private const int ConfigurationLoadFailedEventId = 6000;
    private const int RandomLength = 43;
    private const int ManyCalls = 5;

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
    private static IIdentityProvider PortOf(ResumeApiFactory host)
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
    /// A handler in the chain of the adapter's HTTP client that records the path of every request the adapter
    /// sends to its provider, and passes the request on.
    /// </summary>
    private sealed class RecordingHandler : DelegatingHandler
    {
        internal RecordingHandler(ConcurrentQueue<string> asked)
        {
            _asked = asked;
        }

        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
        {
            _asked.Enqueue(item: request.RequestUri.ShouldNotBeNull().AbsolutePath);
            return base.SendAsync(request: request, cancellationToken: cancellationToken);
        }

        private readonly ConcurrentQueue<string> _asked;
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

        /// <summary>Finds the entries the loggers of one category wrote so far, oldest first.</summary>
        internal IReadOnlyList<LoggedEntry> InCategory(string category)
        {
            return
            [
                .. _entries.Where(predicate: entry => string.Equals(
                        a: entry.Category,
                        b: category,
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
