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
using StoredSignInStore = ResumeConstructor.Core.DAL.Accounts.AccountSignInStore;

namespace ResumeConstructor.Core.IntegrationTests.Session;

/// <summary>
/// Proofs of the stamp check of a session, on the real host with a test clock in place of the clock. The
/// security stamp of an account changes when its password is set again. A session holds the stamp its account
/// had at the sign-in, and the host compares it with the stored stamp when the cookie is as old as
/// <c>Session:StampCheckInterval</c>, five minutes, or older. A session with an outdated stamp, or whose account
/// is gone, then reads as signed out, a route that needs a session answers 401, and the answer deletes the
/// cookie. A session whose stamp is current gets its cookie again, so the stored stamp is read once in an
/// interval and not on every call: every test counts the reads of the stored stamp. Until the check, at most one
/// interval after the change, the older session still works. No test waits in real time, and every test sends
/// the cookie itself.
/// </summary>
public sealed class SessionStampTests
{
    /// <summary>
    /// The password of the account is set again, which changes its stamp. One interval after the sign-in the
    /// session reads as signed out, the answer deletes the cookie, and the stored stamp was read once.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_StampChangedAfterTheInterval_IsSignedOutAndDeletesTheCookie()
    {
        var clock = new TestClock(now: _start);
        var reads = new StampReads();
        await using ResumeApiFactory factory = CreateFactory(clock: clock, reads: reads);
        using HttpClient client = CreateClient(factory: factory);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        string cookie = await SignInAsync(client: client, password: TestAccounts.Password);
        await ChangeTheStampAsync(factory: factory, accountId: accountId);
        int readsBefore = reads.Count;
        clock.Advance(by: _interval);

        Answer answer = await GetSessionAsync(client: client, cookie: cookie);

        ShouldBeSignedOut(answer: answer);
        ShouldDeleteTheSessionCookie(answer: answer);
        (reads.Count - readsBefore).ShouldBe(expected: 1);
    }

    /// <summary>
    /// The password of the account is set again. One interval after the sign-in a call of the language route,
    /// which needs a session, answers 401 as a problem body with the code <c>NotSignedIn</c>, the answer deletes
    /// the cookie, and the language of the account is not changed.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PutLanguage_StampChangedAfterTheInterval_Returns401NotSignedIn()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock, reads: new StampReads());
        using HttpClient client = CreateClient(factory: factory);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        string cookie = await SignInAsync(client: client, password: TestAccounts.Password);
        await ChangeTheStampAsync(factory: factory, accountId: accountId);
        clock.Advance(by: _interval);

        Answer answer = await PutLanguageAsync(client: client, cookie: cookie);
        string stored = await ReadLanguageAsync(factory: factory, accountId: accountId);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        answer.Member(name: "code").ShouldBe(expected: "NotSignedIn");
        ShouldDeleteTheSessionCookie(answer: answer);
        stored.ShouldBe(expected: TestAccounts.Language);
    }

    /// <summary>
    /// The window the stamp check leaves: the password of the account is set again, and one second before the
    /// interval has passed the session still reads as signed in, the answer sets no cookie, and the stored stamp
    /// was not read.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_StampChangedWithinTheInterval_IsStillSignedIn()
    {
        var clock = new TestClock(now: _start);
        var reads = new StampReads();
        await using ResumeApiFactory factory = CreateFactory(clock: clock, reads: reads);
        using HttpClient client = CreateClient(factory: factory);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        string cookie = await SignInAsync(client: client, password: TestAccounts.Password);
        await ChangeTheStampAsync(factory: factory, accountId: accountId);
        int readsBefore = reads.Count;
        clock.Advance(by: _interval - _oneSecond);

        Answer answer = await GetSessionAsync(client: client, cookie: cookie);

        ShouldBeSignedIn(answer: answer);
        answer.SetCookies.ShouldBeEmpty();
        (reads.Count - readsBefore).ShouldBe(expected: 0);
    }

    /// <summary>
    /// A session whose stamp is still current is asked about once in an interval. A call one second before the
    /// interval has passed sets no cookie and reads no stamp. The first call at the interval reads the stored
    /// stamp once and sets the cookie again, with a new value. A call a minute later with the new cookie sets no
    /// cookie and reads no stamp. All three calls read as signed in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_SameStampAfterTheInterval_ReissuesTheCookieOnce()
    {
        var clock = new TestClock(now: _start);
        var reads = new StampReads();
        await using ResumeApiFactory factory = CreateFactory(clock: clock, reads: reads);
        using HttpClient client = CreateClient(factory: factory);
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        string cookie = await SignInAsync(client: client, password: TestAccounts.Password);
        int readsBefore = reads.Count;
        clock.Advance(by: _interval - _oneSecond);

        Answer within = await GetSessionAsync(client: client, cookie: cookie);
        int readsWithin = reads.Count - readsBefore;
        clock.Advance(by: _oneSecond);
        Answer atTheInterval = await GetSessionAsync(client: client, cookie: cookie);
        int readsAtTheInterval = reads.Count - readsBefore;
        clock.Advance(by: _oneMinute);
        string reissued = CookieOf(answer: atTheInterval);
        Answer aMinuteLater = await GetSessionAsync(client: client, cookie: reissued);
        int readsAMinuteLater = reads.Count - readsBefore;

        ShouldBeSignedIn(answer: within);
        within.SetCookies.ShouldBeEmpty();
        readsWithin.ShouldBe(expected: 0);
        ShouldBeSignedIn(answer: atTheInterval);
        string.Equals(a: reissued, b: cookie, comparisonType: StringComparison.Ordinal).ShouldBeFalse();
        readsAtTheInterval.ShouldBe(expected: 1);
        ShouldBeSignedIn(answer: aMinuteLater);
        aMinuteLater.SetCookies.ShouldBeEmpty();
        readsAMinuteLater.ShouldBe(expected: 1);
    }

    /// <summary>
    /// The row of the account is removed. One interval after the sign-in the stamp check asks for the stored
    /// stamp once and finds none: the session reads as signed out and the answer deletes the cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSession_AccountGoneAfterTheInterval_IsSignedOut()
    {
        var clock = new TestClock(now: _start);
        var reads = new StampReads();
        await using ResumeApiFactory factory = CreateFactory(clock: clock, reads: reads);
        using HttpClient client = CreateClient(factory: factory);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        string cookie = await SignInAsync(client: client, password: TestAccounts.Password);
        await RemoveAccountAsync(factory: factory, accountId: accountId);
        int readsBefore = reads.Count;
        clock.Advance(by: _interval);

        Answer answer = await GetSessionAsync(client: client, cookie: cookie);

        ShouldBeSignedOut(answer: answer);
        ShouldDeleteTheSessionCookie(answer: answer);
        (reads.Count - readsBefore).ShouldBe(expected: 1);
    }

    /// <summary>
    /// A sign-in after the stamp changed is not refused by the check: the password of the account is set again,
    /// and one interval later the browser signs in with the new password while it still sends the cookie from
    /// before the change, as a browser does. The check ends the old session on that call, and the last cookie
    /// the answer sets is the new session: one more interval later it still reads as signed in, while the cookie
    /// from before the change reads as signed out and is deleted.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_AfterAStampChange_GivesAWorkingSession()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory factory = CreateFactory(clock: clock, reads: new StampReads());
        using HttpClient client = CreateClient(factory: factory);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        string cookieFromBefore = await SignInAsync(client: client, password: TestAccounts.Password);
        await ChangeTheStampAsync(factory: factory, accountId: accountId);
        clock.Advance(by: _interval);

        string cookie = await SignInAsync(client: client, password: NewPassword, cookie: cookieFromBefore);
        clock.Advance(by: _interval);
        Answer answer = await GetSessionAsync(client: client, cookie: cookie);
        Answer fromBefore = await GetSessionAsync(client: client, cookie: cookieFromBefore);

        ShouldBeSignedIn(answer: answer);
        ShouldBeSignedOut(answer: fromBefore);
        ShouldDeleteTheSessionCookie(answer: fromBefore);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string NewPassword = "Another-Password-No-002";
    private const string Spanish = "es";
    private const string CookieName = "rc_session";
    private const string CookieHeader = "Cookie";
    private const string SetCookieHeader = "Set-Cookie";
    private const string ExpiresAttribute = "expires=";
    private const string ProblemMediaType = "application/problem+json";

    private static readonly TimeSpan _interval = TimeSpan.FromMinutes(minutes: 5);
    private static readonly TimeSpan _oneSecond = TimeSpan.FromSeconds(seconds: 1);
    private static readonly TimeSpan _oneMinute = TimeSpan.FromMinutes(minutes: 1);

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

    private static ResumeApiFactory CreateFactory(TestClock clock, StampReads reads)
    {
        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<TimeProvider>(implementationInstance: clock);
            services.AddScoped<IAccountSignInStore>(implementationFactory: provider => new CountingSignInStore(
                    inner: ActivatorUtilities.CreateInstance<StoredSignInStore>(provider: provider),
                    reads: reads));
        });
    }

    private static HttpClient CreateClient(ResumeApiFactory factory)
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
        string[] parts = answer.SetCookies.ShouldHaveSingleItem().Split(
                separator: ';',
                options: StringSplitOptions.TrimEntries);
        parts[0].ShouldBe(expected: $"{CookieName}=");
        string expires = parts
                .Where(predicate: part => part.StartsWith(
                        value: ExpiresAttribute,
                        comparisonType: StringComparison.OrdinalIgnoreCase))
                .ShouldHaveSingleItem();
        var expiry = DateTimeOffset.Parse(
                input: expires[ExpiresAttribute.Length..],
                formatProvider: CultureInfo.InvariantCulture,
                styles: DateTimeStyles.AssumeUniversal);
        expiry.ShouldBeLessThan(expected: _start);
    }

    private static string CookieOf(Answer answer)
    {
        return ValueOf(setCookie: answer.SetCookies.ShouldHaveSingleItem());
    }

    private static string ValueOf(string setCookie)
    {
        string pair = setCookie.Split(separator: ';')[0];
        pair.ShouldStartWith(expected: $"{CookieName}=");
        string value = pair[(CookieName.Length + 1)..];
        value.ShouldNotBeNullOrWhiteSpace();
        return value;
    }

    private static async Task<string> SignInAsync(HttpClient client, string password, string? cookie = null)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Post, requestUri: ApiRoutes.AccountSignIn)
        {
            Content = JsonContent.Create(inputValue: new SignInRequestDto(email: Email, password: password)),
        };

        Answer answer = await SendAsync(client: client, request: request, cookie: cookie);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.SetCookies.ShouldNotBeEmpty();
        return ValueOf(setCookie: answer.SetCookies[^1]);
    }

    private static async Task<Answer> GetSessionAsync(HttpClient client, string cookie)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Get, requestUri: ApiRoutes.AccountSession);
        return await SendAsync(client: client, request: request, cookie: cookie);
    }

    private static async Task<Answer> PutLanguageAsync(HttpClient client, string cookie)
    {
        using var request = new HttpRequestMessage(method: HttpMethod.Put, requestUri: ApiRoutes.AccountLanguage)
        {
            Content = JsonContent.Create(inputValue: new SetLanguageRequestDto(language: Spanish)),
        };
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

    private static async Task ChangeTheStampAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore accounts = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        IAccountLinkStore links = scope.ServiceProvider.GetRequiredService<IAccountLinkStore>();
        string? token = await accounts.CreatePasswordResetTokenAsync(accountId: accountId, cancellationToken: Token);
        LinkOutcome outcome = await links.ResetPasswordAsync(
                accountId: accountId,
                token: token.ShouldNotBeNull(),
                newPassword: NewPassword,
                cancellationToken: Token);
        outcome.ShouldBe(expected: LinkOutcome.Done);
    }

    private static async Task<string> ReadLanguageAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore accounts = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        AccountDto? account = await accounts.FindByIdAsync(accountId: accountId, cancellationToken: Token);
        return account.ShouldNotBeNull().Language;
    }

    private static async Task RemoveAccountAsync(ResumeApiFactory factory, Guid accountId)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        int removed = await context.Set<StoredAccount>()
                .Where(predicate: account => account.Id == accountId)
                .ExecuteDeleteAsync(cancellationToken: Token);
        removed.ShouldBe(expected: 1);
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

    private sealed class StampReads
    {
        internal int Count
        {
            get { return Volatile.Read(location: ref _count); }
        }

        internal void Add()
        {
            _ = Interlocked.Increment(location: ref _count);
        }

        private int _count;
    }

    private sealed class CountingSignInStore : IAccountSignInStore
    {
        public CountingSignInStore(IAccountSignInStore inner, StampReads reads)
        {
            _inner = inner;
            _reads = reads;
        }

        public Task<PasswordCheckResultDto> CheckPasswordAsync(
                string email,
                string password,
                CancellationToken cancellationToken)
        {
            return _inner.CheckPasswordAsync(email: email, password: password, cancellationToken: cancellationToken);
        }

        public Task<string?> GetSecurityStampAsync(Guid accountId, CancellationToken cancellationToken)
        {
            _reads.Add();
            return _inner.GetSecurityStampAsync(accountId: accountId, cancellationToken: cancellationToken);
        }

        private readonly IAccountSignInStore _inner;
        private readonly StampReads _reads;
    }
}
