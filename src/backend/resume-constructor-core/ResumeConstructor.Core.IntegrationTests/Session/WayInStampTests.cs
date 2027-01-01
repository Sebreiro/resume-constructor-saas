using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Session;

/// <summary>
/// Tests of the session after a change of the ways to sign in, through the routes that add and remove the
/// password of the signed-in account. A change that is made gives the account a new security stamp. The answer
/// of the route gives the browser that made the change its session cookie again, with the new stamp, so that
/// browser stays signed in; every other session of the account ends at its next stamp check. A change that is
/// refused sets no cookie and ends no session. Each test runs on a host with a test clock and moves the clock
/// past the interval of the stamp check, so no test waits. A session is the value of its cookie: a test sends
/// it with a request by hand, through a client that keeps no cookie, so it decides which browser asks.
/// </summary>
public sealed class WayInStampTests
{
    /// <summary>
    /// An account that signed in with Google adds a password. The answer is 204 and sets the session cookie,
    /// with a new value and an expiry, and the account has a new security stamp. One interval later the stamp
    /// check is due: the new cookie reads as signed in, and the cookie from before the change reads as signed
    /// out and is deleted, so the browser stays signed in only because the answer gave it the cookie again.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSetPassword_Done_IssuesTheCookieAgainAndThisBrowserStaysSignedIn()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory host = CreateHost(clock: clock);
        using HttpClient client = CreateClient(host: host);
        await AddGoogleAccountAsync(host: host, withPassword: false);
        string before = await SignInWithGoogleAsync(host: host);
        string stampBefore = await ReadStampAsync(host: host);

        Answer answer = await SetPasswordAsync(client: client, cookie: before, password: NewPassword);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        string stampAfter = await ReadStampAsync(host: host);
        string.Equals(a: stampAfter, b: stampBefore, comparisonType: StringComparison.Ordinal).ShouldBeFalse();
        await ShouldKeepOnlyTheNewCookieAsync(client: client, clock: clock, answer: answer, before: before);
    }

    /// <summary>
    /// An account that has a password and a Google link removes the password. The answer is 204 and sets the
    /// session cookie, with a new value and an expiry, and the account has a new security stamp. One interval
    /// later the new cookie reads as signed in, and the cookie from before the change reads as signed out and
    /// is deleted.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostRemovePassword_Done_IssuesTheCookieAgainAndThisBrowserStaysSignedIn()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory host = CreateHost(clock: clock);
        using HttpClient client = CreateClient(host: host);
        await AddGoogleAccountAsync(host: host, withPassword: true);
        string before = await SignInWithGoogleAsync(host: host);
        string stampBefore = await ReadStampAsync(host: host);

        Answer answer = await RemovePasswordAsync(client: client, cookie: before);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        string stampAfter = await ReadStampAsync(host: host);
        string.Equals(a: stampAfter, b: stampBefore, comparisonType: StringComparison.Ordinal).ShouldBeFalse();
        await ShouldKeepOnlyTheNewCookieAsync(client: client, clock: clock, answer: answer, before: before);
    }

    /// <summary>
    /// Two browsers are signed in to one account, and the first adds a password. One second before the interval
    /// has passed the second browser still reads as signed in and gets no cookie: the window the stamp check
    /// leaves. At the interval its stamp is checked: it reads as signed out and its cookie is deleted. The
    /// browser that made the change reads as signed in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSetPassword_Done_EndsEveryOtherSession()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory host = CreateHost(clock: clock);
        using HttpClient client = CreateClient(host: host);
        await AddGoogleAccountAsync(host: host, withPassword: false);
        string first = await SignInWithGoogleAsync(host: host);
        string other = await SignInWithGoogleAsync(host: host);

        Answer answer = await SetPasswordAsync(client: client, cookie: first, password: NewPassword);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        await ShouldEndTheOtherSessionAsync(client: client, clock: clock, answer: answer, other: other);
    }

    /// <summary>
    /// Two browsers are signed in to one account, and the first removes the password. One second before the
    /// interval has passed the second browser still reads as signed in and gets no cookie. At the interval it
    /// reads as signed out and its cookie is deleted. The browser that made the change reads as signed in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostRemovePassword_Done_EndsEveryOtherSession()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory host = CreateHost(clock: clock);
        using HttpClient client = CreateClient(host: host);
        await AddGoogleAccountAsync(host: host, withPassword: true);
        string first = await SignInWithGoogleAsync(host: host);
        string other = await SignInWithGoogleAsync(host: host);

        Answer answer = await RemovePasswordAsync(client: client, cookie: first);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        await ShouldEndTheOtherSessionAsync(client: client, clock: clock, answer: answer, other: other);
    }

    /// <summary>
    /// A change that is refused changes nothing of a session. The cases are a password for an account that has
    /// one, a password that is too short, and the removal of a password that is the last way in. Two browsers
    /// are signed in to the account, and the first asks for the change. The answer is the refusal and sets no
    /// cookie, and the account keeps its security stamp. One interval later the stamp of both sessions is
    /// checked, and both browsers read as signed in.
    /// </summary>
    /// <param name="account">Which ways in the account has: a password alone, or a Google link alone.</param>
    /// <param name="route">The route that is asked for the change.</param>
    /// <param name="newPassword">The password of the body, or nothing for a request without a body.</param>
    /// <param name="status">The status of the refusal.</param>
    /// <param name="code">The code of the problem body of the refusal.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(WithPassword, ApiRoutes.AccountSetPassword, NewPassword, 409, "PasswordAlreadySet")]
    [InlineData(WithGoogle, ApiRoutes.AccountSetPassword, ShortPassword, 400, "ValidationFailed")]
    [InlineData(WithPassword, ApiRoutes.AccountRemovePassword, null, 409, "LastSignInMethod")]
    public async Task PostWayInChange_AnyRefusedChange_SetsNoCookieAndEndsNoSession(
            string account,
            string route,
            string? newPassword,
            int status,
            string code)
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory host = CreateHost(clock: clock);
        using HttpClient client = CreateClient(host: host);
        string[] sessions = await SignInTwiceAsync(host: host, client: client, account: account);
        string stampBefore = await ReadStampAsync(host: host);

        Answer answer = await PostAsync(client: client, route: route, cookie: sessions[0], newPassword: newPassword);
        clock.Advance(by: _interval);
        Answer thisBrowser = await GetSessionAsync(client: client, cookie: sessions[0]);
        Answer otherBrowser = await GetSessionAsync(client: client, cookie: sessions[1]);

        ((int)answer.StatusCode).ShouldBe(expected: status);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        answer.Member(name: "code").ShouldBe(expected: code);
        answer.SetCookies.ShouldBeEmpty();
        (await ReadStampAsync(host: host)).ShouldBe(expected: stampBefore);
        ShouldBeSignedIn(answer: thisBrowser);
        ShouldBeSignedIn(answer: otherBrowser);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string Subject = "google-subject-of-ada";
    private const string NewPassword = "Another-Password-No-002";
    private const string ShortPassword = "too-short";
    private const string WithPassword = "a password";
    private const string WithGoogle = "a Google link";
    private const string CookieName = "rc_session";
    private const string CookieHeader = "Cookie";
    private const string SetCookieHeader = "Set-Cookie";
    private const string ExpiresAttribute = "expires=";
    private const string HttpOnlyAttribute = "httponly";
    private const string ProblemMediaType = "application/problem+json";

    private static readonly TimeSpan _interval = TimeSpan.FromMinutes(minutes: 5);
    private static readonly TimeSpan _oneSecond = TimeSpan.FromSeconds(seconds: 1);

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

    private static ResumeApiFactory CreateHost(TestClock clock)
    {
        return new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
    }

    private static HttpClient CreateClient(ResumeApiFactory host)
    {
        return host.CreateClient(options: new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false,
        });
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

    private static string NewSessionOf(Answer answer, DateTimeOffset now)
    {
        string[] parts = PartsOf(setCookie: answer.SetCookies.ShouldHaveSingleItem());
        parts[0].ShouldStartWith(expected: $"{CookieName}=");
        string value = parts[0][(CookieName.Length + 1)..];
        value.ShouldNotBeNullOrWhiteSpace();
        ExpiryOf(parts: parts).ShouldBeGreaterThan(expected: now);
        parts.Contains(value: HttpOnlyAttribute, comparer: StringComparer.OrdinalIgnoreCase).ShouldBeTrue();
        return value;
    }

    private static string[] PartsOf(string setCookie)
    {
        return setCookie.Split(separator: ';', options: StringSplitOptions.TrimEntries);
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

    private static async Task ShouldKeepOnlyTheNewCookieAsync(
            HttpClient client,
            TestClock clock,
            Answer answer,
            string before)
    {
        string issued = NewSessionOf(answer: answer, now: clock.GetUtcNow());
        string.Equals(a: issued, b: before, comparisonType: StringComparison.Ordinal).ShouldBeFalse();
        clock.Advance(by: _interval);

        Answer withTheNewCookie = await GetSessionAsync(client: client, cookie: issued);
        Answer withTheOldCookie = await GetSessionAsync(client: client, cookie: before);

        ShouldBeSignedIn(answer: withTheNewCookie);
        ShouldBeSignedOut(answer: withTheOldCookie);
        ShouldDeleteTheSessionCookie(answer: withTheOldCookie);
    }

    private static async Task ShouldEndTheOtherSessionAsync(
            HttpClient client,
            TestClock clock,
            Answer answer,
            string other)
    {
        string issued = NewSessionOf(answer: answer, now: clock.GetUtcNow());
        clock.Advance(by: _interval - _oneSecond);
        Answer withinTheInterval = await GetSessionAsync(client: client, cookie: other);
        clock.Advance(by: _oneSecond);
        Answer atTheInterval = await GetSessionAsync(client: client, cookie: other);
        Answer thisBrowser = await GetSessionAsync(client: client, cookie: issued);

        ShouldBeSignedIn(answer: withinTheInterval);
        withinTheInterval.SetCookies.ShouldBeEmpty();
        ShouldBeSignedOut(answer: atTheInterval);
        ShouldDeleteTheSessionCookie(answer: atTheInterval);
        ShouldBeSignedIn(answer: thisBrowser);
    }

    private static async Task AddGoogleAccountAsync(ResumeApiFactory host, bool withPassword)
    {
        Guid accountId = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        if (!withPassword)
        {
            return;
        }

        await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
        IAccountLoginStore logins = scope.ServiceProvider.GetRequiredService<IAccountLoginStore>();
        LoginChangeResultDto added = await logins.AddPasswordAsync(
                accountId: accountId,
                password: TestAccounts.Password,
                securityStamp: await TestAccounts.SecurityStampOfAsync(factory: host, accountId: accountId),
                cancellationToken: Token);
        added.Outcome.ShouldBe(expected: LoginChangeOutcome.Done);
    }

    private static async Task<string[]> SignInTwiceAsync(ResumeApiFactory host, HttpClient client, string account)
    {
        if (string.Equals(a: account, b: WithGoogle, comparisonType: StringComparison.Ordinal))
        {
            await AddGoogleAccountAsync(host: host, withPassword: false);
            return [await SignInWithGoogleAsync(host: host), await SignInWithGoogleAsync(host: host)];
        }

        _ = await TestAccounts.CreateVerifiedAsync(factory: host, client: client, email: Email);
        return [await SignInWithPasswordAsync(client: client), await SignInWithPasswordAsync(client: client)];
    }

    private static async Task<string> SignInWithGoogleAsync(ResumeApiFactory host)
    {
        using HttpClient browser = GoogleFlow.CreateClient(factory: host);
        using HttpResponseMessage callback = await GoogleFlow.SignInAsync(
                client: browser,
                email: Email,
                subject: Subject);

        string? header = GoogleFlow.SetCookieOf(response: callback, name: GoogleFlow.SessionCookie);
        string value = GoogleFlow.CookieValueOf(setCookie: header.ShouldNotBeNull());
        value.ShouldNotBeNullOrWhiteSpace();
        return value;
    }

    private static async Task<string> SignInWithPasswordAsync(HttpClient client)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Post, requestUri: ApiRoutes.AccountSignIn)
        {
            Content = JsonContent.Create(
                    inputValue: new SignInRequestDto(email: Email, password: TestAccounts.Password)),
        };

        Answer answer = await SendAsync(client: client, request: request, cookie: null);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        string value = GoogleFlow.CookieValueOf(setCookie: answer.SetCookies.ShouldHaveSingleItem());
        value.ShouldNotBeNullOrWhiteSpace();
        return value;
    }

    private static async Task<Answer> SetPasswordAsync(HttpClient client, string cookie, string password)
    {
        return await PostAsync(
                client: client,
                route: ApiRoutes.AccountSetPassword,
                cookie: cookie,
                newPassword: password);
    }

    private static async Task<Answer> RemovePasswordAsync(HttpClient client, string cookie)
    {
        return await PostAsync(
                client: client,
                route: ApiRoutes.AccountRemovePassword,
                cookie: cookie,
                newPassword: null);
    }

    private static async Task<Answer> PostAsync(HttpClient client, string route, string cookie, string? newPassword)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Post, requestUri: route);
        if (newPassword is not null)
        {
            request.Content = JsonContent.Create(inputValue: new SetPasswordRequestDto(newPassword: newPassword));
        }

        return await SendAsync(client: client, request: request, cookie: cookie);
    }

    private static async Task<Answer> GetSessionAsync(HttpClient client, string cookie)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Get, requestUri: ApiRoutes.AccountSession);
        return await SendAsync(client: client, request: request, cookie: cookie);
    }

    private static async Task<Answer> SendAsync(HttpClient client, HttpRequestMessage request, string? cookie)
    {
        if (cookie is not null)
        {
            request.Headers.Add(name: CookieHeader, value: $"{CookieName}={cookie}");
        }

        using HttpResponseMessage response = await client.SendAsync(request: request, cancellationToken: Token);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        string[] setCookies = response.Headers.TryGetValues(
                name: SetCookieHeader,
                values: out IEnumerable<string>? values)
                ? [.. values]
                : [];
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                text: text,
                setCookies: setCookies);
    }

    private static async Task<string> ReadStampAsync(ResumeApiFactory host)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                host.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        StoredAccount[] accounts = await context.Set<StoredAccount>()
                .AsNoTracking()
                .ToArrayAsync(cancellationToken: Token);
        return accounts.ShouldHaveSingleItem().SecurityStamp.ShouldNotBeNull();
    }

    private sealed class Answer
    {
        internal Answer(HttpStatusCode statusCode, string? mediaType, string text, IReadOnlyList<string> setCookies)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            Text = text;
            SetCookies = setCookies;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal string Text { get; }

        internal IReadOnlyList<string> SetCookies { get; }

        internal string? Member(string name)
        {
            var body = JsonNode.Parse(json: Text);
            return body.ShouldNotBeNull().AsObject()[name]?.GetValue<string>();
        }
    }
}
