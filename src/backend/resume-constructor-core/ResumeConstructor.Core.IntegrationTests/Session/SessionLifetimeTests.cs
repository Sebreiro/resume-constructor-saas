using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Session;

/// <summary>
/// Proofs of how long a session lives, on the real host with a test clock in place of the clock. A session that
/// is not used ends after <c>Session:Lifetime</c>, thirty days. The lifetime slides: a session used in the second
/// half of its lifetime gets its cookie again and lives a full lifetime from then, and a session used in the
/// first half gets no cookie. The keys that protect the cookie are stored in the database, so a second host on
/// the same database accepts the cookie of the first and a host on another database does not. No test waits in
/// real time, and every test sends the cookie itself, so no answer depends on the clock of the test process.
/// </summary>
public sealed class SessionLifetimeTests
{
    /// <summary>
    /// Twenty-nine days after the sign-in, with no call in between, the session still reads as signed in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_TwentyNineDaysLater_IsStillSignedIn()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        using HttpClient client = CreateClient(factory: factory);
        string cookie = await CreateAccountAndSignInAsync(factory: factory, client: client);
        clock.Advance(by: TimeSpan.FromDays(days: 29));

        Answer answer = await GetSessionAsync(client: client, cookie: cookie);

        ShouldBeSignedIn(answer: answer);
    }

    /// <summary>
    /// Thirty-one days after the sign-in, with no call in between, the session has ended: it reads as signed out
    /// and the answer deletes the cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_ThirtyOneDaysLaterWithoutUse_IsSignedOut()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        using HttpClient client = CreateClient(factory: factory);
        string cookie = await CreateAccountAndSignInAsync(factory: factory, client: client);
        clock.Advance(by: TimeSpan.FromDays(days: 31));

        Answer answer = await GetSessionAsync(client: client, cookie: cookie);

        ShouldBeSignedOut(answer: answer);
        ShouldDeleteTheSessionCookie(answer: answer);
    }

    /// <summary>
    /// A call sixteen days after the sign-in, in the second half of the lifetime, sets the cookie again with an
    /// expiry a full lifetime after the call. Twenty days later, thirty-six days after the sign-in, the new
    /// cookie still reads as signed in and the first cookie reads as signed out. The host has a stamp check
    /// interval of forty days, so the cookie is set again by the sliding alone.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_UsedAfterHalfTheLifetime_RenewsTheCookie()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory shared = CreateFactory(clock: clock);
        await using WebApplicationFactory<Program> factory = WithAStampCheckEveryFortyDays(shared: shared);
        using HttpClient client = CreateClient(factory: factory);
        string cookie = await CreateAccountAndSignInAsync(factory: factory, client: client);
        clock.Advance(by: TimeSpan.FromDays(days: 16));

        Answer renewing = await GetSessionAsync(client: client, cookie: cookie);
        string renewed = RenewedCookieOf(answer: renewing, expiry: clock.GetUtcNow() + _lifetime);
        clock.Advance(by: TimeSpan.FromDays(days: 20));
        Answer withTheNewCookie = await GetSessionAsync(client: client, cookie: renewed);
        Answer withTheFirstCookie = await GetSessionAsync(client: client, cookie: cookie);

        ShouldBeSignedIn(answer: renewing);
        string.Equals(a: renewed, b: cookie, comparisonType: StringComparison.Ordinal).ShouldBeFalse();
        ShouldBeSignedIn(answer: withTheNewCookie);
        ShouldBeSignedOut(answer: withTheFirstCookie);
    }

    /// <summary>
    /// A call fourteen days after the sign-in, in the first half of the lifetime, reads as signed in and sets no
    /// cookie. The host has a stamp check interval of forty days, so only the sliding is seen.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_UsedBeforeHalfTheLifetime_SetsNoCookie()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory shared = CreateFactory(clock: clock);
        await using WebApplicationFactory<Program> factory = WithAStampCheckEveryFortyDays(shared: shared);
        using HttpClient client = CreateClient(factory: factory);
        string cookie = await CreateAccountAndSignInAsync(factory: factory, client: client);
        clock.Advance(by: TimeSpan.FromDays(days: 14));

        Answer answer = await GetSessionAsync(client: client, cookie: cookie);

        ShouldBeSignedIn(answer: answer);
        answer.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// Two hosts are built on one database file. The cookie that the first host issued reads as signed in on
    /// the second, as it does after a restart of the host.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_SecondHostOnTheSameDatabase_AcceptsTheCookie()
    {
        using var folder = new TempFolder();
        string databasePath = Path.Combine(path1: folder.FullPath, path2: DatabaseFileName);
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory first = CreateFactory(clock: clock, databasePath: databasePath);
        using HttpClient clientOfFirst = CreateClient(factory: first);
        string cookie = await CreateAccountAndSignInAsync(factory: first, client: clientOfFirst);
        await using ResumeApiFactory second = CreateFactory(clock: clock, databasePath: databasePath);
        using HttpClient clientOfSecond = CreateClient(factory: second);

        Answer answer = await GetSessionAsync(client: clientOfSecond, cookie: cookie);

        ShouldBeSignedIn(answer: answer);
        answer.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// A host with a database of its own has keys of its own: the cookie that another host issued reads as
    /// signed out there, and the answer deletes it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_HostOnAnotherDatabase_ReadsAsSignedOut()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory first = CreateFactory(clock: clock);
        using HttpClient clientOfFirst = CreateClient(factory: first);
        string cookie = await CreateAccountAndSignInAsync(factory: first, client: clientOfFirst);
        await using ResumeApiFactory other = CreateFactory(clock: clock);
        using HttpClient clientOfOther = CreateClient(factory: other);

        Answer answer = await GetSessionAsync(client: clientOfOther, cookie: cookie);

        ShouldBeSignedOut(answer: answer);
        ShouldDeleteTheSessionCookie(answer: answer);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string CookieName = "rc_session";
    private const string CookieHeader = "Cookie";
    private const string SetCookieHeader = "Set-Cookie";
    private const string ExpiresAttribute = "expires=";
    private const string DatabaseFileName = "resume-constructor.db";
    private const string StampCheckIntervalKey = "Session:StampCheckInterval";
    private const string FortyDays = "40.00:00:00";

    private static readonly TimeSpan _lifetime = TimeSpan.FromDays(days: 30);

    private static readonly DateTimeOffset _start = new(
            year: 2027,
            month: 2,
            day: 3,
            hour: 4,
            minute: 5,
            second: 6,
            offset: TimeSpan.Zero);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static ResumeApiFactory CreateFactory(TestClock clock, string? databasePath = null)
    {
        return new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock),
                databasePath: databasePath);
    }

    private static WebApplicationFactory<Program> WithAStampCheckEveryFortyDays(ResumeApiFactory shared)
    {
        return shared.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: StampCheckIntervalKey, value: FortyDays));
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory)
    {
        return factory.CreateClient(options: new WebApplicationFactoryClientOptions { HandleCookies = false });
    }

    private static void ShouldBeSignedIn(Answer answer)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        answer.Member(name: "state").ShouldBe(expected: "SignedIn");
        answer.Member(name: "email").ShouldBe(expected: Email);
    }

    private static void ShouldBeSignedOut(Answer answer)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        answer.Member(name: "state").ShouldBe(expected: "SignedOut");
    }

    private static void ShouldDeleteTheSessionCookie(Answer answer)
    {
        string[] parts = PartsOf(setCookie: answer.SetCookies.ShouldHaveSingleItem());

        parts[0].ShouldBe(expected: $"{CookieName}=");
        ExpiryOf(parts: parts).ShouldBeLessThan(expected: _start);
    }

    private static string RenewedCookieOf(Answer answer, DateTimeOffset expiry)
    {
        string[] parts = PartsOf(setCookie: answer.SetCookies.ShouldHaveSingleItem());

        ExpiryOf(parts: parts).ShouldBe(expected: expiry);
        return ValueOf(parts: parts);
    }

    private static string[] PartsOf(string setCookie)
    {
        return setCookie.Split(separator: ';', options: StringSplitOptions.TrimEntries);
    }

    private static string ValueOf(string[] parts)
    {
        parts[0].ShouldStartWith(expected: $"{CookieName}=");
        string value = parts[0][(CookieName.Length + 1)..];
        value.ShouldNotBeNullOrWhiteSpace();
        return value;
    }

    private static DateTimeOffset ExpiryOf(string[] parts)
    {
        string expires = parts
                .Where(predicate: part => part.StartsWith(
                        value: ExpiresAttribute,
                        comparisonType: StringComparison.OrdinalIgnoreCase))
                .ShouldHaveSingleItem();
        return DateTimeOffset.Parse(
                input: expires[ExpiresAttribute.Length..],
                formatProvider: CultureInfo.InvariantCulture,
                styles: DateTimeStyles.AssumeUniversal);
    }

    private static async Task<string> CreateAccountAndSignInAsync(
            WebApplicationFactory<Program> factory,
            HttpClient client)
    {
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        using var request = new HttpRequestMessage(method: HttpMethod.Post, requestUri: ApiRoutes.AccountSignIn)
        {
            Content = JsonContent.Create(
                    inputValue: new SignInRequestDto(email: Email, password: TestAccounts.Password)),
        };

        Answer answer = await SendAsync(client: client, request: request);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        return ValueOf(parts: PartsOf(setCookie: answer.SetCookies.ShouldHaveSingleItem()));
    }

    private static async Task<Answer> GetSessionAsync(HttpClient client, string cookie)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Get, requestUri: ApiRoutes.AccountSession);
        request.Headers.Add(name: CookieHeader, value: $"{CookieName}={cookie}");
        return await SendAsync(client: client, request: request);
    }

    private static async Task<Answer> SendAsync(HttpClient client, HttpRequestMessage request)
    {
        using HttpResponseMessage response = await client.SendAsync(request: request, cancellationToken: Token);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        string[] setCookies = response.Headers.TryGetValues(
                name: SetCookieHeader,
                values: out IEnumerable<string>? values)
                ? [.. values]
                : [];
        return new Answer(statusCode: response.StatusCode, text: text, setCookies: setCookies);
    }

    private sealed class Answer
    {
        internal Answer(HttpStatusCode statusCode, string text, IReadOnlyList<string> setCookies)
        {
            StatusCode = statusCode;
            Text = text;
            SetCookies = setCookies;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string Text { get; }

        internal IReadOnlyList<string> SetCookies { get; }

        internal string? Member(string name)
        {
            var body = JsonNode.Parse(json: Text);
            return body.ShouldNotBeNull().AsObject()[name]?.GetValue<string>();
        }
    }

    private sealed class TempFolder : IDisposable
    {
        public void Dispose()
        {
            ResumeApiFactory.ClearConnectionPools();
            Directory.Delete(path: FullPath, recursive: true);
        }

        internal TempFolder()
        {
            FullPath = Directory.CreateTempSubdirectory(prefix: "resume-constructor-session-").FullName;
        }

        internal string FullPath { get; }
    }
}
