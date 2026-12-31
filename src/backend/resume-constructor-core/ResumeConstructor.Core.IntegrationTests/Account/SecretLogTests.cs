using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs that the account flow writes no secret to a log, on the real host. One browser runs the whole flow
/// through the routes: sign-up, the link of the caught verification e-mail, a sign-in with a wrong password,
/// a sign-in, a change of the language, forgot-password, the link of the caught reset e-mail with a new
/// password, a sign-in with the new password and sign-out. The host of the tests writes every level of every
/// category, down to <c>Trace</c>, and a logger provider of the tests keeps every entry whole: the category,
/// the written message, every named value, the exception and the values of the scopes around it. No entry holds
/// the address, a password, a token, the text <c>token=</c> of a link, the public address of the app or the
/// value of a session cookie, and no entry is at <c>Error</c> or above.
/// </summary>
public sealed class SecretLogTests
{
    /// <summary>
    /// After the whole flow no log entry, at any level, holds the e-mail address, the password, the wrong
    /// password, the new password, the token of the verification link, the token of the reset link, the text
    /// <c>token=</c>, the public address of the app or the value of either session cookie. The address is
    /// looked for without regard to letter case, because the account stores it in upper case too.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AccountFlow_FromSignUpToSignOut_LogsNoSecret()
    {
        using var logs = new EveryLogEntry();
        await using ResumeApiFactory shared = CreateFactory(logs: logs);
        await using WebApplicationFactory<Program> factory = WritingEveryLevel(shared: shared);

        IReadOnlyList<Secret> secrets = await RunTheAccountFlowAsync(factory: factory, mailFolder: shared.MailFolder);

        IReadOnlyList<LoggedEntry> entries = logs.Entries;
        ShouldHoldTheFlow(entries: entries);
        string[] found =
        [
            .. secrets.SelectMany(selector: secret => entries
                    .Where(predicate: entry => entry.Holds(secret: secret))
                    .Select(selector: entry => $"{secret.Name} in {entry.Describe()}")),
        ];
        found.ShouldBeEmpty();
    }

    /// <summary>
    /// The whole flow, with its refused sign-in, writes no log entry at <c>Error</c> or <c>Critical</c>: a
    /// refusal of a request is not an error of the service.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AccountFlow_FromSignUpToSignOut_LogsNoEntryAtErrorOrAbove()
    {
        using var logs = new EveryLogEntry();
        await using ResumeApiFactory shared = CreateFactory(logs: logs);
        await using WebApplicationFactory<Program> factory = WritingEveryLevel(shared: shared);

        _ = await RunTheAccountFlowAsync(factory: factory, mailFolder: shared.MailFolder);

        IReadOnlyList<LoggedEntry> entries = logs.Entries;
        ShouldHoldTheFlow(entries: entries);
        string[] errors =
        [
            .. entries.Where(predicate: entry => entry.Level >= LogLevel.Error)
                    .Select(selector: entry => entry.Describe()),
        ];
        errors.ShouldBeEmpty();
    }

    private const string Email = "ada.lovelace@example.test";
    private const string NewPassword = "Another-Password-No-002";
    private const string WrongPassword = "Not-The-Password-No-004";
    private const string Spanish = "es";
    private const string PublicAddress = "https://app.test";
    private const string TokenOfALink = "token=";
    private const string VerifyEmailPage = "/verify-email";
    private const string ResetPasswordPage = "/reset-password";
    private const string CookieName = "rc_session";
    private const string SetCookieHeader = "Set-Cookie";
    private const string EveryLevel = "Trace";
    private const string RequestLogCategory = "Microsoft.AspNetCore.HttpLogging.HttpLoggingMiddleware";
    private const string ProductNamespace = "ResumeConstructor.";
    private const int MailWaitSeconds = 30;

    private static readonly TimeSpan _mailPollInterval = TimeSpan.FromMilliseconds(milliseconds: 50);

    private static readonly string[] _levelSettings =
    [
        "Logging:LogLevel:Default",
        "Logging:LogLevel:Microsoft.AspNetCore.Hosting.Diagnostics",
        "Logging:LogLevel:Microsoft.AspNetCore.Routing",
    ];

    private static readonly string[] _routesOfTheFlow =
    [
        ApiRoutes.AccountSignUp,
        ApiRoutes.AccountVerifyEmail,
        ApiRoutes.AccountSignIn,
        ApiRoutes.AccountLanguage,
        ApiRoutes.AccountForgotPassword,
        ApiRoutes.AccountResetPassword,
        ApiRoutes.AccountSignOut,
    ];

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static ResumeApiFactory CreateFactory(EveryLogEntry logs)
    {
        return new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: logs));
    }

    /// <summary>
    /// Derives a host that writes every level: the default level and the two categories the settings file of
    /// the host names are set to <c>Trace</c>, so no entry of the flow is held back before it reaches a logger.
    /// </summary>
    private static WebApplicationFactory<Program> WritingEveryLevel(ResumeApiFactory shared)
    {
        return shared.WithWebHostBuilder(configuration: builder =>
        {
            foreach (string setting in _levelSettings)
            {
                builder.UseSetting(key: setting, value: EveryLevel);
            }
        });
    }

    /// <summary>
    /// The capture saw the flow and saw every level: it holds the request line of every route of the flow, an
    /// entry of the product's own code and an entry below <c>Information</c>.
    /// </summary>
    private static void ShouldHoldTheFlow(IReadOnlyList<LoggedEntry> entries)
    {
        foreach (string route in _routesOfTheFlow)
        {
            entries.Any(predicate: entry => IsSame(first: entry.Category, second: RequestLogCategory)
                    && entry.Text.Contains(value: route, comparisonType: StringComparison.Ordinal))
                    .ShouldBeTrue(customMessage: route);
        }

        entries.Any(predicate: entry => entry.Category.StartsWith(
                value: ProductNamespace,
                comparisonType: StringComparison.Ordinal)).ShouldBeTrue();
        entries.Any(predicate: entry => entry.Level < LogLevel.Information).ShouldBeTrue();
    }

    private static bool IsSame(string first, string second)
    {
        return string.Equals(a: first, b: second, comparisonType: StringComparison.Ordinal);
    }

    private static JsonObject SignUpBody()
    {
        return new JsonObject
        {
            ["email"] = Email,
            ["password"] = TestAccounts.Password,
            ["acceptsDocuments"] = true,
            ["termsVersion"] = TestAccounts.DocumentVersion,
            ["privacyVersion"] = TestAccounts.DocumentVersion,
            ["language"] = TestAccounts.Language,
        };
    }

    private static JsonObject SignInBody(string password)
    {
        return new JsonObject { ["email"] = Email, ["password"] = password };
    }

    private static JsonObject ForgotBody()
    {
        return new JsonObject { ["email"] = Email };
    }

    private static JsonObject LinkBody(MailLink.Target link)
    {
        return new JsonObject { ["accountId"] = link.AccountIdText, ["token"] = link.Token };
    }

    private static JsonObject ResetBody(MailLink.Target link)
    {
        JsonObject body = LinkBody(link: link);
        body["newPassword"] = NewPassword;
        return body;
    }

    /// <summary>
    /// Runs the account flow of one browser through the routes, from sign-up to sign-out, and expects the
    /// planned status of every step. It answers the secrets the flow used, each with its name.
    /// </summary>
    private static async Task<IReadOnlyList<Secret>> RunTheAccountFlowAsync(
            WebApplicationFactory<Program> factory,
            string mailFolder)
    {
        using HttpClient client = factory.CreateClient();
        await PostAsync(client: client, route: ApiRoutes.AccountSignUp, body: SignUpBody());
        MailLink.Target verification = await WaitForLinkAsync(folder: mailFolder, page: VerifyEmailPage);
        await PostAsync(client: client, route: ApiRoutes.AccountVerifyEmail, body: LinkBody(link: verification));
        _ = await SendAsync(
                client: client,
                method: HttpMethod.Post,
                route: ApiRoutes.AccountSignIn,
                body: SignInBody(password: WrongPassword),
                expected: HttpStatusCode.Unauthorized);
        string firstCookie = await SignInAsync(client: client, password: TestAccounts.Password);
        _ = await SendAsync(
                client: client,
                method: HttpMethod.Put,
                route: ApiRoutes.AccountLanguage,
                body: new JsonObject { ["language"] = Spanish },
                expected: HttpStatusCode.NoContent);
        await PostAsync(client: client, route: ApiRoutes.AccountForgotPassword, body: ForgotBody());
        MailLink.Target reset = await WaitForLinkAsync(folder: mailFolder, page: ResetPasswordPage);
        await PostAsync(client: client, route: ApiRoutes.AccountResetPassword, body: ResetBody(link: reset));
        string secondCookie = await SignInAsync(client: client, password: NewPassword);
        await PostAsync(client: client, route: ApiRoutes.AccountSignOut, body: null);
        return
        [
            new Secret(name: "the address", value: Email, ignoresCase: true),
            new Secret(name: "the password", value: TestAccounts.Password),
            new Secret(name: "the wrong password", value: WrongPassword),
            new Secret(name: "the new password", value: NewPassword),
            new Secret(name: "the verification token", value: verification.Token),
            new Secret(name: "the reset token", value: reset.Token),
            new Secret(name: "the token of a link", value: TokenOfALink),
            new Secret(name: "the public address", value: PublicAddress, ignoresCase: true),
            new Secret(name: "the first session cookie", value: firstCookie),
            new Secret(name: "the second session cookie", value: secondCookie),
        ];
    }

    private static async Task<string> SignInAsync(HttpClient client, string password)
    {
        string[] setCookies = await SendAsync(
                client: client,
                method: HttpMethod.Post,
                route: ApiRoutes.AccountSignIn,
                body: SignInBody(password: password),
                expected: HttpStatusCode.NoContent);
        setCookies.ShouldNotBeEmpty();
        string pair = setCookies[^1].Split(separator: ';')[0];
        pair.ShouldStartWith(expected: $"{CookieName}=");
        string value = pair[(CookieName.Length + 1)..];
        value.ShouldNotBeNullOrWhiteSpace();
        return value;
    }

    /// <summary>
    /// Waits for the caught e-mail of the address whose one link opens the given page, and reads the link. The
    /// e-mail holds the public address of the app, which the test looks for in the log afterwards. The wait is
    /// bounded, so a missing e-mail fails the test and never hangs it.
    /// </summary>
    private static async Task<MailLink.Target> WaitForLinkAsync(string folder, string page)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(token: Token);
        bound.CancelAfter(delay: TimeSpan.FromSeconds(seconds: MailWaitSeconds));
        try
        {
            while (true)
            {
                foreach (CaughtMail.Message mail in CaughtMail.ReadAll(folder: folder))
                {
                    mail.Recipient.ShouldBe(expected: Email);
                    mail.Body.ShouldContain(expected: PublicAddress);
                    MailLink.Target link = MailLink.Parse(body: mail.Body);
                    if (IsSame(first: link.Path, second: page))
                    {
                        return link;
                    }
                }

                await Task.Delay(delay: _mailPollInterval, cancellationToken: bound.Token);
            }
        }
        catch (OperationCanceledException exception) when (bound.IsCancellationRequested)
        {
            throw new TimeoutException(
                    message: $"The folder {folder} did not hold an e-mail with a link to {page} in time.",
                    innerException: exception);
        }
    }

    private static async Task PostAsync(HttpClient client, string route, JsonObject? body)
    {
        _ = await SendAsync(
                client: client,
                method: HttpMethod.Post,
                route: route,
                body: body,
                expected: HttpStatusCode.NoContent);
    }

    private static async Task<string[]> SendAsync(
            HttpClient client,
            HttpMethod method,
            string route,
            JsonObject? body,
            HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(method: method, requestUri: route);
        if (body is not null)
        {
            request.Content = JsonContent.Create(inputValue: body);
        }

        using HttpResponseMessage response = await client.SendAsync(request: request, cancellationToken: Token);

        response.StatusCode.ShouldBe(expected: expected, customMessage: route);
        return response.Headers.TryGetValues(name: SetCookieHeader, values: out IEnumerable<string>? values)
                ? [.. values]
                : [];
    }

    /// <summary>
    /// A value that no log entry may hold, with the name a failed test calls it by. It is looked for letter by
    /// letter, or without regard to letter case when it says so.
    /// </summary>
    private sealed class Secret
    {
        internal Secret(string name, string value, bool ignoresCase = false)
        {
            Name = name;
            Value = value;
            Comparison = ignoresCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        }

        internal string Name { get; }

        internal string Value { get; }

        internal StringComparison Comparison { get; }
    }

    /// <summary>
    /// One log entry the host wrote, whole: its category, its level, its event id and one text that holds the
    /// category, the written message, every named value, the exception and the values of the scopes around it.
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

        internal bool Holds(Secret secret)
        {
            return Text.Contains(value: secret.Value, comparisonType: secret.Comparison);
        }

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
    private sealed class EveryLogEntry : ILoggerProvider, ISupportExternalScope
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

        internal IReadOnlyList<LoggedEntry> Entries
        {
            get { return [.. _entries]; }
        }

        private const string Separator = " | ";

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
            text.Append(value: category).Append(value: Separator).Append(value: formatter(state, exception));
            AppendValues(text: text, state: state);
            if (exception is not null)
            {
                text.Append(value: Separator).Append(value: exception);
            }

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

            internal CategoryLogger(EveryLogEntry owner, string category)
            {
                _owner = owner;
                _category = category;
            }

            private readonly EveryLogEntry _owner;
            private readonly string _category;
        }
    }
}
