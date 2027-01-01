using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.Integration.Google;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Proofs of the health check and the warm-up of the client of the identity provider, on the real host. After
/// its start a host loads the configuration of its provider once, and the check <c>google</c> of the health
/// endpoint says whether a configuration is held: <c>Healthy</c> when it is, <c>Degraded</c> when it is not. A
/// host that cannot reach its provider still starts, writes one warning and answers 200, because the check is
/// not critical. A request to the health endpoint never asks the provider anything. A Development test host
/// reaches the stand-in in process; a Production test host asks its own process and finds an unknown path.
/// </summary>
public sealed class GoogleHealthTests
{
    /// <summary>
    /// A Development host has loaded the configuration of the stand-in by the time it answers: the health
    /// endpoint answers 200 with the overall status <c>Healthy</c>, and its check <c>google</c> is
    /// <c>Healthy</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetHealth_DevelopmentHost_ReportsGoogleAsHealthy()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = host.CreateClient();

        Health health = await ReadHealthAsync(client: client);

        health.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: health.Body);
        health.Status.ShouldBe(expected: Healthy);
        health.StatusOf(name: GoogleCheckName).ShouldBe(expected: Healthy);
    }

    /// <summary>
    /// A host whose provider cannot be reached starts and answers 200: the overall status is <c>Degraded</c>,
    /// the check <c>google</c> is <c>Degraded</c>, and the checks of the database and of the mail adapter are
    /// <c>Healthy</c>. Sign-in with a password still works, so the product is not taken out of a load balancer.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetHealth_ProviderNotReachable_Returns200Degraded()
    {
        await using var host = new ResumeApiFactory(environment: Environments.Production);
        using HttpClient client = host.CreateClient();

        Health health = await ReadHealthAsync(client: client);

        health.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: health.Body);
        health.Status.ShouldBe(expected: Degraded);
        health.StatusOf(name: GoogleCheckName).ShouldBe(expected: Degraded);
        health.StatusOf(name: DatabaseCheckName).ShouldBe(expected: Healthy);
        health.StatusOf(name: MailCheckName).ShouldBe(expected: Healthy);
    }

    /// <summary>
    /// A host whose provider cannot be reached writes one warning of the client at its start. The warning names
    /// the type of the exception, and holds neither an address, nor the client id, nor the client secret.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Start_ProviderNotReachable_LogsOneWarningWithoutAValue()
    {
        using var log = new AdapterLog();
        await using var host = new ResumeApiFactory(environment: Environments.Production, testServices: log.AddTo);
        using HttpClient client = host.CreateClient();

        LoggedEntry warning = log.Entries.ShouldHaveSingleItem();

        warning.Level.ShouldBe(expected: LogLevel.Warning);
        warning.EventId.ShouldBe(expected: ConfigurationLoadFailedEventId);
        warning.Text.ShouldContain(expected: typeof(HttpRequestException).FullName.ShouldNotBeNull());
        foreach (string value in _valuesOfTheHost)
        {
            warning.Text.ShouldNotContain(expected: value, caseSensitivity: Case.Insensitive);
        }
    }

    /// <summary>
    /// A host whose provider does not answer at all still starts: the warm-up gives up after its bound, which
    /// is shorter than the timeout of the HTTP client, and writes one warning of its own that names the type of
    /// the exception. The health endpoint then answers 200 with the check <c>google</c> as <c>Degraded</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Start_ProviderDoesNotAnswer_StartsWithOneWarningAndReadsDegraded()
    {
        using var log = new AdapterLog();
        await using var host = new ResumeApiFactory(testServices: services =>
        {
            log.AddTo(services: services);
            SilentProvider.AddTo(services: services);
        });
        using HttpClient client = host.CreateClient();

        Health health = await ReadHealthAsync(client: client);

        LoggedEntry warning = log.Entries.ShouldHaveSingleItem();
        warning.Level.ShouldBe(expected: LogLevel.Warning);
        warning.EventId.ShouldBe(expected: WarmUpFailedEventId);
        warning.Text.ShouldContain(expected: "CanceledException", caseSensitivity: Case.Sensitive);
        warning.Text.ShouldNotContain(expected: "://", caseSensitivity: Case.Sensitive);
        health.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: health.Body);
        health.StatusOf(name: GoogleCheckName).ShouldBe(expected: Degraded);
    }

    /// <summary>
    /// A request to the health endpoint asks the provider nothing. The host asked its provider at its start,
    /// for the discovery document first; after ten requests to the health endpoint the list of what the client
    /// asked is the same, on a host that holds a configuration and on a host that holds none.
    /// </summary>
    /// <param name="environment">The environment of the host.</param>
    /// <param name="status">The status of the check <c>google</c> on that host.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("Development", Healthy)]
    [InlineData("Production", Degraded)]
    public async Task GetHealth_ManyRequests_AskTheProviderNothing(string environment, string status)
    {
        var calls = new ProviderCalls();
        await using var host = new ResumeApiFactory(environment: environment, testServices: calls.AddTo);
        using HttpClient client = host.CreateClient();
        string[] askedAtTheStart = calls.Paths;

        for (int request = 0; request < ManyRequests; request++)
        {
            Health health = await ReadHealthAsync(client: client);
            health.StatusOf(name: GoogleCheckName).ShouldBe(expected: status, customMessage: health.Body);
        }

        askedAtTheStart.ShouldNotBeEmpty();
        askedAtTheStart[0].ShouldEndWith(expected: DiscoveryPath, caseSensitivity: Case.Sensitive);
        calls.Paths.ShouldBe(expected: askedAtTheStart);
    }

    /// <summary>
    /// The configuration is loaded once at the start: a Development host asked the stand-in for the discovery
    /// document one time and for its keys one time, and nothing else.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Start_DevelopmentHost_LoadsTheConfigurationOnce()
    {
        var calls = new ProviderCalls();
        await using var host = new ResumeApiFactory(testServices: calls.AddTo);
        using HttpClient client = host.CreateClient();

        calls.Paths.ShouldBe(expected: [StandInDiscoveryPath, StandInKeysPath]);
    }

    /// <summary>
    /// The check <c>google</c> is registered once and tagged <c>non-critical</c> and nothing else, so an
    /// identity provider that is away degrades the health endpoint and never fails it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task HealthChecks_GoogleCheck_IsTaggedNonCritical()
    {
        await using var host = new ResumeApiFactory();

        HealthCheckRegistration registration = host.Services
                .GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations
                .Where(predicate: candidate => IsSame(first: candidate.Name, second: GoogleCheckName))
                .ShouldHaveSingleItem();

        registration.Tags.ShouldBe(expected: [NonCriticalTag]);
    }

    private const string GoogleCheckName = "google";
    private const string DatabaseCheckName = "database";
    private const string MailCheckName = "mail";
    private const string NonCriticalTag = "non-critical";
    private const string Healthy = "Healthy";
    private const string Degraded = "Degraded";

    private const string AdapterNamespace = "ResumeConstructor.Core.Integration.Google";
    private const int ConfigurationLoadFailedEventId = 6000;
    private const int WarmUpFailedEventId = 6003;

    private const string DiscoveryPath = "/.well-known/openid-configuration";
    private const string StandInDiscoveryPath = "/dev/google-stand-in" + DiscoveryPath;
    private const string StandInKeysPath = "/dev/google-stand-in/keys";
    private const int ManyRequests = 10;

    /// <summary>
    /// What a warning may not hold on a Production test host: the authority of the base settings file, any
    /// address, and the client values the test host gives.
    /// </summary>
    private static readonly string[] _valuesOfTheHost =
    [
        "accounts.google.com",
        "://",
        "test-client-id",
        "test-client-secret",
    ];

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static bool IsSame(string first, string second)
    {
        return string.Equals(a: first, b: second, comparisonType: StringComparison.Ordinal);
    }

    private static async Task<Health> ReadHealthAsync(HttpClient client)
    {
        using HttpResponseMessage response = await client.GetAsync(
                requestUri: ApiRoutes.Health,
                cancellationToken: Token);
        string body = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        return new Health(statusCode: response.StatusCode, body: body);
    }

    /// <summary>One answer of the health endpoint: its status code and its body.</summary>
    private sealed class Health
    {
        internal Health(HttpStatusCode statusCode, string body)
        {
            StatusCode = statusCode;
            Body = body;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string Body { get; }

        /// <summary>Gets the overall status of the body.</summary>
        internal string? Status
        {
            get
            {
                using var document = JsonDocument.Parse(json: Body);
                return document.RootElement.GetProperty(propertyName: "status").GetString();
            }
        }

        /// <summary>Finds the status of one check of the body, or nothing when the body has no such check.</summary>
        internal string? StatusOf(string name)
        {
            using var document = JsonDocument.Parse(json: Body);
            JsonElement checks = document.RootElement.GetProperty(propertyName: "checks");
            return checks.TryGetProperty(propertyName: name, value: out JsonElement check)
                    ? check.GetProperty(propertyName: "status").GetString()
                    : null;
        }
    }

    /// <summary>
    /// What the client asked of its provider on one host: the path of every request, oldest first. A test adds
    /// it to the services of its host, where it puts a recording handler into the chain of the HTTP client of
    /// the client.
    /// </summary>
    private sealed class ProviderCalls
    {
        internal string[] Paths
        {
            get { return [.. _paths]; }
        }

        internal void AddTo(IServiceCollection services)
        {
            services.AddHttpClient(name: GoogleRegistration.HttpClientName)
                    .AddHttpMessageHandler(configureHandler: () => new RecordingHandler(paths: _paths));
        }

        private readonly ConcurrentQueue<string> _paths = new();

        private sealed class RecordingHandler : DelegatingHandler
        {
            internal RecordingHandler(ConcurrentQueue<string> paths)
            {
                _paths = paths;
            }

            /// <inheritdoc />
            protected override Task<HttpResponseMessage> SendAsync(
                    HttpRequestMessage request,
                    CancellationToken cancellationToken)
            {
                _paths.Enqueue(item: request.RequestUri.ShouldNotBeNull().AbsolutePath);
                return base.SendAsync(request: request, cancellationToken: cancellationToken);
            }

            private readonly ConcurrentQueue<string> _paths;
        }
    }

    /// <summary>
    /// A provider that never answers: a handler in the chain of the HTTP client of the client that waits until
    /// its request is cancelled.
    /// </summary>
    private sealed class SilentProvider : DelegatingHandler
    {
        internal static void AddTo(IServiceCollection services)
        {
            services.AddHttpClient(name: GoogleRegistration.HttpClientName)
                    .AddHttpMessageHandler(configureHandler: () => new SilentProvider());
        }

        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
        {
            var never = new TaskCompletionSource<HttpResponseMessage>();
            return never.Task.WaitAsync(cancellationToken: cancellationToken);
        }
    }

    /// <summary>
    /// One log entry of the client of the identity provider, whole: its level, its event id and one text that
    /// holds the written message, every named value and the exception.
    /// </summary>
    private sealed class LoggedEntry
    {
        internal LoggedEntry(LogLevel level, int eventId, string text)
        {
            Level = level;
            EventId = eventId;
            Text = text;
        }

        internal LogLevel Level { get; }

        internal int EventId { get; }

        internal string Text { get; }
    }

    /// <summary>
    /// A logger provider that keeps every entry the client of the identity provider writes on one host, whole,
    /// so a test can look for a value that no entry may hold in the written message, in the named values and
    /// in the exception. Entries of other categories are not kept.
    /// </summary>
    private sealed class AdapterLog : ILoggerProvider
    {
        /// <inheritdoc />
        public ILogger CreateLogger(string categoryName)
        {
            bool ofTheAdapter = categoryName.StartsWith(
                    value: AdapterNamespace + ".",
                    comparisonType: StringComparison.Ordinal);
            return new CategoryLogger(entries: ofTheAdapter ? _entries : null);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _entries.Clear();
        }

        /// <summary>Gets every entry the client wrote so far, oldest first.</summary>
        internal IReadOnlyList<LoggedEntry> Entries
        {
            get { return [.. _entries]; }
        }

        internal void AddTo(IServiceCollection services)
        {
            services.AddSingleton<ILoggerProvider>(implementationInstance: this);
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
                return _entries is not null;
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
                _entries?.Enqueue(item: new LoggedEntry(
                        level: logLevel,
                        eventId: eventId.Id,
                        text: string.Join(separator: Separator, value: parts)));
            }

            internal CategoryLogger(ConcurrentQueue<LoggedEntry>? entries)
            {
                _entries = entries;
            }

            private readonly ConcurrentQueue<LoggedEntry>? _entries;
        }
    }
}
