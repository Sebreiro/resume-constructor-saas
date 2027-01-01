using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Proofs of the callback of a sign-in with Google for the two ways a sign-in goes on, on the real host with
/// the Google stand-in. A browser starts a sign-in, signs in at the page of the stand-in and is sent to the
/// callback. When an account stores a link to that Google account, the callback signs the account in and sends
/// the browser to the sign-in page of the app, with the return path the app gave and nothing else. When no
/// account stores the link and the address is new, the callback sets the cookie of a pending sign-up and sends
/// the browser to the page that finishes a sign-up; no account is made or opened. Every answer is a redirect
/// without a body to a page under the public address of the host, whatever the request says, and every answer
/// deletes the flow cookie. No value of a sign-in reaches a log.
/// </summary>
public sealed class GoogleSignInFlowTests
{
    /// <summary>
    /// A sign-in with the Google account an account is linked to answers 302 to the sign-in page of the app
    /// under the public address, with no value in the address, and sets the session cookie: the session route
    /// then answers that the browser is signed in as the account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_LinkedAccount_SetsTheSessionCookieAndRedirectsToSignIn()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);

        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(client: client, email: Email, subject: Subject);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: GoogleFlow.SignInPage);
        GoogleFlow.Sets(response: answer, name: GoogleFlow.SessionCookie).ShouldBeTrue();
        GoogleFlow.Sets(response: answer, name: GoogleFlow.PendingSignUpCookie).ShouldBeFalse();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// The return path the app gave at the start comes back as the one value <c>returnTo</c> of the address of
    /// the sign-in page, escaped as a value of a query, so it reads back unchanged with its own query and its
    /// blank.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_LinkedAccountWithReturnTo_AppendsItUnchanged()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);

        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(
                client: client,
                email: Email,
                subject: Subject,
                returnTo: ReturnPath);

        string location = GoogleFlow.LocationOf(response: answer);
        location.ShouldBe(expected: SignInPageWith(returnTo: ReturnPath));
        Dictionary<string, StringValues> query = GoogleFlow.QueryOf(address: location);
        query.Keys.ShouldBe(expected: [GoogleFlow.ReturnToName]);
        query[GoogleFlow.ReturnToName].ToString().ShouldBe(expected: ReturnPath);
    }

    /// <summary>
    /// A return path that is the address of another site is given back to the app as a value and is never the
    /// address the browser is sent to: the redirect still goes to the sign-in page under the public address,
    /// and what the other address holds, a value <c>google</c> included, stays inside the one value.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ReturnToOfAnotherSite_IsAppendedAndNeverFollowed()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);

        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(
                client: client,
                email: Email,
                subject: Subject,
                returnTo: AddressOfAnotherSite);

        string location = GoogleFlow.LocationOf(response: answer);
        location.ShouldStartWith(expected: GoogleFlow.SignInPage + "?", caseSensitivity: Case.Sensitive);
        new Uri(uriString: location).GetLeftPart(part: UriPartial.Path).ShouldBe(expected: GoogleFlow.SignInPage);
        Dictionary<string, StringValues> query = GoogleFlow.QueryOf(address: location);
        query.Keys.ShouldBe(expected: [GoogleFlow.ReturnToName]);
        query[GoogleFlow.ReturnToName].ToString().ShouldBe(expected: AddressOfAnotherSite);
    }

    /// <summary>
    /// The Google account is known by its subject, never by its address. When Google reports another address
    /// for the subject an account is linked to, the sign-in opens that same account, the account keeps its own
    /// address, and nothing is made or started for the address Google reports now.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_SameSubjectWithAnotherAddressAtGoogle_OpensTheSameAccountAndKeepsItsAddress()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);

        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(
                client: client,
                email: OtherEmail,
                subject: Subject);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: GoogleFlow.SignInPage);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
        AccountDto account = (await GoogleFlow.FindAccountAsync(factory: host, email: Email)).ShouldNotBeNull();
        account.Id.ShouldBe(expected: accountId);
        (await GoogleFlow.FindAccountAsync(factory: host, email: OtherEmail)).ShouldBeNull();
        GoogleFlow.Sets(response: answer, name: GoogleFlow.PendingSignUpCookie).ShouldBeFalse();
    }

    /// <summary>
    /// A user who signs in with Google twice reaches the same account both times: once more in the same
    /// browser and once in a second browser, each session is the session of the one linked account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_SignInTwice_OpensTheSameAccountBothTimes()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient browser = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);

        using HttpResponseMessage first = await GoogleFlow.SignInAsync(client: browser, email: Email, subject: Subject);
        using HttpResponseMessage again = await GoogleFlow.SignInAsync(client: browser, email: Email, subject: Subject);
        using HttpResponseMessage elsewhere = await GoogleFlow.SignInAsync(
                client: otherBrowser,
                email: Email,
                subject: Subject);

        HttpResponseMessage[] answers = [first, again, elsewhere];
        foreach (HttpResponseMessage answer in answers)
        {
            GoogleFlow.LocationOf(response: answer).ShouldBe(expected: GoogleFlow.SignInPage);
            GoogleFlow.Sets(response: answer, name: GoogleFlow.SessionCookie).ShouldBeTrue();
        }

        (await GoogleFlow.SignedInEmailAsync(client: browser)).ShouldBe(expected: Email);
        (await GoogleFlow.SignedInEmailAsync(client: otherBrowser)).ShouldBe(expected: Email);
        AccountDto account = (await GoogleFlow.FindAccountAsync(factory: host, email: Email)).ShouldNotBeNull();
        account.Id.ShouldBe(expected: accountId);
    }

    /// <summary>
    /// A sign-in with a Google account no account is linked to, for an address no account holds, starts a
    /// sign-up: the answer is 302 to the page of the app that finishes a sign-up with Google, and it sets the
    /// cookie <c>rc_google_sign_up</c>, <c>HttpOnly</c>, <c>SameSite=Lax</c>, with the path
    /// <c>/api/account/google</c>, a max age of 900 seconds, the fifteen minutes of the setting
    /// <c>Google:SignUpLifetime</c>, and no domain. The cookie shows neither the address nor the subject. No
    /// session cookie is set, the browser stays signed out, and no account exists for the address.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_NewAddress_SetsThePendingSignUpCookieAndRedirectsToTheConsentPage()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(client: client, email: Email, subject: Subject);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: GoogleFlow.SignUpPage);
        string cookie = GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.PendingSignUpCookie)
                .ShouldNotBeNull();
        string value = GoogleFlow.CookieValueOf(setCookie: cookie);
        value.ShouldNotBeNullOrWhiteSpace();
        GoogleFlow.CookieAttributeOf(setCookie: cookie, attribute: "httponly").ShouldNotBeNull();
        GoogleFlow.CookieAttributeOf(setCookie: cookie, attribute: "samesite").ShouldNotBeNull()
                .ToLowerInvariant().ShouldBe(expected: "lax");
        GoogleFlow.CookieAttributeOf(setCookie: cookie, attribute: "path").ShouldBe(expected: GoogleFlow.CookiePath);
        GoogleFlow.CookieAttributeOf(setCookie: cookie, attribute: "max-age").ShouldBe(expected: "900");
        GoogleFlow.CookieAttributeOf(setCookie: cookie, attribute: "domain").ShouldBeNull();
        GoogleFlow.CookieAttributeOf(setCookie: cookie, attribute: "secure").ShouldBeNull();
        string[] readable = [value, Encoding.Latin1.GetString(bytes: WebEncoders.Base64UrlDecode(input: value))];
        readable.Where(predicate: text => Holds(text: text, value: Email) || Holds(text: text, value: Subject))
                .ShouldBeEmpty();
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
        (await GoogleFlow.FindAccountAsync(factory: host, email: Email)).ShouldBeNull();
    }

    /// <summary>
    /// The flow cookie is used once: the answer of the callback deletes it, with the path it was set with,
    /// both when the sign-in opens a linked account and when it starts a sign-up.
    /// </summary>
    /// <param name="linked">Whether an account is linked to the Google account that signs in.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Callback_AnyOutcome_DeletesTheFlowCookie(bool linked)
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        using HttpResponseMessage answer = await SignInAsync(host: host, client: client, linked: linked);

        _ = GoogleFlow.LocationOf(response: answer);
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.FlowCookie).ShouldBeTrue();
    }

    /// <summary>
    /// The callback answers with a redirect and nothing else, both when the sign-in opens a linked account and
    /// when it starts a sign-up: the status 302, an address under the public address of the host, no body and
    /// no media type, and an answer that may not be stored.
    /// </summary>
    /// <param name="linked">Whether an account is linked to the Google account that signs in.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Callback_AnyOutcome_IsARedirectWithoutABody(bool linked)
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        using HttpResponseMessage answer = await SignInAsync(host: host, client: client, linked: linked);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.Redirect);
        GoogleFlow.LocationOf(response: answer)
                .ShouldStartWith(expected: GoogleFlow.PublicAddress + "/", caseSensitivity: Case.Sensitive);
        (await answer.Content.ReadAsByteArrayAsync(cancellationToken: Token)).ShouldBeEmpty();
        answer.Content.Headers.ContentType.ShouldBeNull();
        answer.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
    }

    /// <summary>
    /// The address the browser is sent to never follows the <c>Host</c> header of the request. A callback that
    /// names another host in that header still redirects to the sign-in page under the public address of the
    /// host and signs the linked account in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_AnotherHostHeader_StillRedirectsUnderThePublicAddress()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        string address = await GoogleFlow.StartAsync(client: client, returnTo: ReturnPath);
        Uri callback = await StandInPage.SubmitAsync(client: client, address: address, email: Email, subject: Subject);
        using var request = new HttpRequestMessage(method: HttpMethod.Get, requestUri: callback.PathAndQuery);
        request.Headers.Host = OtherHost;

        using HttpResponseMessage answer = await client.SendAsync(request: request, cancellationToken: Token);

        string location = GoogleFlow.LocationOf(response: answer);
        location.ShouldNotContain(expected: OtherHost);
        location.ShouldBe(expected: SignInPageWith(returnTo: ReturnPath));
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// A visitor who is signed in as one account and finishes a sign-in with a Google account that another
    /// account is linked to is signed in as the linked account afterwards: the session cookie is replaced.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_VisitorSignedInAsAnotherAccount_IsSignedInAsTheLinkedOne()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await TestAccounts.CreateVerifiedAsync(factory: host, client: client, email: OtherEmail);
        await TestAccounts.SignInAsync(client: client, email: OtherEmail);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        string? before = await GoogleFlow.SignedInEmailAsync(client: client);

        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(client: client, email: Email, subject: Subject);

        before.ShouldBe(expected: OtherEmail);
        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: GoogleFlow.SignInPage);
        GoogleFlow.Sets(response: answer, name: GoogleFlow.SessionCookie).ShouldBeTrue();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// No value of a sign-in reaches a log, whatever the level: on a host that writes every level, a sign-in
    /// that opens a linked account and one that starts a sign-up leave no log entry with the code, the state
    /// value, the nonce, the PKCE verifier, the subject of the Google account or the value of a cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_AnyOutcome_WritesNoSecretToALog()
    {
        using var logs = new EveryLogLine();
        await using var shared = new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: logs));
        await using WebApplicationFactory<Program> host = shared.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: DefaultLogLevelKey, value: EveryLevel));
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);

        string[] ofTheSignIn = await SignInAndTellTheSecretsAsync(
                host: host,
                client: client,
                email: Email,
                subject: Subject,
                page: GoogleFlow.SignInPage);
        string[] ofTheSignUp = await SignInAndTellTheSecretsAsync(
                host: host,
                client: client,
                email: OtherEmail,
                subject: OtherSubject,
                page: GoogleFlow.SignUpPage);

        logs.Lines.ShouldNotBeEmpty();
        string[] secrets = [Subject, OtherSubject, .. ofTheSignIn, .. ofTheSignUp];
        foreach (string secret in secrets)
        {
            secret.ShouldNotBeNullOrWhiteSpace();
            logs.Lines.Where(predicate: line => Holds(text: line, value: secret)).ShouldBeEmpty();
        }
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";
    private const string Subject = "google-subject-of-ada-000000000001";
    private const string OtherSubject = "google-subject-of-grace-0000000002";
    private const string ReturnPath = "/resumes/42?tab=history&note=a b";
    private const string AddressOfAnotherSite = "https://other-site.example/take?google=connected&returnTo=/x";
    private const string OtherHost = "other-site.example";
    private const string DefaultLogLevelKey = "Logging:LogLevel:Default";
    private const string EveryLevel = "Trace";
    private const string AddressMember = "address";

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static bool Holds(string text, string value)
    {
        return text.Contains(value: value, comparisonType: StringComparison.Ordinal);
    }

    private static string SignInPageWith(string returnTo)
    {
        return GoogleFlow.SignInPage + "?returnTo=" + Uri.EscapeDataString(stringToEscape: returnTo);
    }

    private static async Task<HttpResponseMessage> SignInAsync(
            WebApplicationFactory<Program> host,
            HttpClient client,
            bool linked)
    {
        if (linked)
        {
            _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        }

        return await GoogleFlow.SignInAsync(client: client, email: Email, subject: Subject);
    }

    private static async Task<string[]> SignInAndTellTheSecretsAsync(
            WebApplicationFactory<Program> host,
            HttpClient client,
            string email,
            string subject,
            string page)
    {
        using HttpResponseMessage started = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountGoogleStart,
                value: GoogleFlow.SignInBody(),
                cancellationToken: Token);
        JsonNode body = (await started.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: Token)).ShouldNotBeNull();
        string flowCookie = GoogleFlow.CookieValueOf(
                setCookie: GoogleFlow.SetCookieOf(response: started, name: GoogleFlow.FlowCookie).ShouldNotBeNull());
        GoogleFlowState flow = FlowOf(host: host, cookieValue: flowCookie);
        Uri callback = await StandInPage.SubmitAsync(
                client: client,
                address: body[AddressMember].ShouldNotBeNull().GetValue<string>(),
                email: email,
                subject: subject);
        Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(queryString: callback.Query);

        using HttpResponseMessage answer = await GoogleFlow.CallbackAsync(client: client, address: callback);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: page);
        string?[] cookies =
        [
            GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie),
            GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.PendingSignUpCookie),
        ];
        string[] given =
        [
            .. cookies.OfType<string>().Select(selector: GoogleFlow.CookieValueOf)
                    .Where(predicate: value => value.Length > 0),
        ];
        given.ShouldHaveSingleItem();
        string[] ofTheFlow = [query["code"].ToString(), query["state"].ToString(), flow.Nonce, flow.CodeVerifier];
        return [.. ofTheFlow, flowCookie, .. given];
    }

    private static GoogleFlowState FlowOf(WebApplicationFactory<Program> host, string cookieValue)
    {
        var request = new DefaultHttpContext();
        request.Request.Headers.Cookie = $"{GoogleFlow.FlowCookie}={cookieValue}";
        GoogleCookies cookies = host.Services.GetRequiredService<GoogleCookies>();
        return cookies.TakeFlow(httpContext: request).ShouldNotBeNull();
    }

    private sealed class EveryLogLine : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName)
        {
            return new LineLogger(lines: _lines);
        }

        public void Dispose()
        {
            _lines.Clear();
        }

        internal IReadOnlyList<string> Lines
        {
            get { return [.. _lines]; }
        }

        private readonly ConcurrentQueue<string> _lines = new();

        private sealed class LineLogger : ILogger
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
                _lines.Enqueue(item: string.Join(separator: " | ", value: parts));
            }

            internal LineLogger(ConcurrentQueue<string> lines)
            {
                _lines = lines;
            }

            private readonly ConcurrentQueue<string> _lines;
        }
    }
}
