using System;
using System.Collections.Generic;
using System.Diagnostics;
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
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.API.Protection;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of the sign-in route on the real host. The right address and password of an account whose address is
/// verified answer 204 and set the one session cookie, <c>rc_session</c>, with its fixed attributes. Every other
/// request gets a problem body with its code and no cookie: 400 for an empty field, 401 for a wrong password and
/// for an unknown address alike, 403 for an address that is not verified, given only after the right password,
/// and 429 with a <c>Retry-After</c> header for a client over its limit. A locked account is answered exactly as
/// an address without an account, 401 with the code <c>InvalidCredentials</c> and no <c>Retry-After</c> header,
/// whatever the password is and whichever client asks, so no answer tells that an address has an account. No
/// answer names another address to go to. The lockout of an account runs on the system clock, so the tests of
/// it wait in real time and move no test clock.
/// </summary>
public sealed class SignInTests
{
    /// <summary>
    /// The right address and password of a verified account answer 204 with no body and exactly one
    /// <c>Set-Cookie</c> header: the cookie <c>rc_session</c> with a value, <c>HttpOnly</c>,
    /// <c>SameSite=Lax</c>, the path <c>/</c> and an expiry between 29 and 31 days ahead, so the cookie outlives
    /// the browser session and no script can read it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_VerifiedAccountRightPassword_Returns204AndSetsTheSessionCookie()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        DateTimeOffset before = TimeProvider.System.GetUtcNow();

        Answer answer = await PostAsync(client: client, email: Email, password: TestAccounts.Password);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        SessionCookie cookie = answer.Cookie();
        cookie.Value.ShouldNotBeNullOrWhiteSpace();
        cookie.Has(attribute: "httponly").ShouldBeTrue();
        cookie.ValueOf(attribute: "samesite").ShouldBe(expected: "lax");
        cookie.ValueOf(attribute: "path").ShouldBe(expected: "/");
        DateTimeOffset expires = cookie.Expires();
        expires.ShouldBeGreaterThan(expected: before + _leastLifetime);
        expires.ShouldBeLessThan(expected: before + _greatestLifetime);
    }

    /// <summary>
    /// A Development host, whose setting <c>Session:CookieSecure</c> is <c>SameAsRequest</c>, called over plain
    /// HTTP sets the session cookie without the <c>Secure</c> attribute, so a browser of the local run keeps it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_DevelopmentHostOverHttp_SetsACookieWithoutSecure()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);

        Answer answer = await PostAsync(client: client, email: Email, password: TestAccounts.Password);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        client.BaseAddress.ShouldNotBeNull().Scheme.ShouldBe(expected: Uri.UriSchemeHttp);
        answer.Cookie().Has(attribute: "secure").ShouldBeFalse();
    }

    /// <summary>
    /// A Production host, whose setting <c>Session:CookieSecure</c> is <c>Always</c>, called over an
    /// <c>https</c> address sets the session cookie with the <c>Secure</c> attribute and the other fixed
    /// attributes.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_ProductionHost_SetsASecureCookie()
    {
        await using var factory = new ResumeApiFactory(environment: Environments.Production);
        using HttpClient client = factory.CreateClient(
                options: new WebApplicationFactoryClientOptions { BaseAddress = new Uri(uriString: HttpsAddress) });
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);

        Answer answer = await PostAsync(client: client, email: Email, password: TestAccounts.Password);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        SessionCookie cookie = answer.Cookie();
        cookie.Has(attribute: "secure").ShouldBeTrue();
        cookie.Has(attribute: "httponly").ShouldBeTrue();
        cookie.ValueOf(attribute: "samesite").ShouldBe(expected: "lax");
    }

    /// <summary>
    /// The address of an account, given with blanks around it and in another letter case, signs in: the address
    /// is trimmed and compared without regard to case.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_AddressWithSpacesAndAnotherLetterCase_SignsIn()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);

        Answer answer = await PostAsync(
                client: client,
                email: $"  {EmailInAnotherCase} ",
                password: TestAccounts.Password);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Cookie().Value.ShouldNotBeNullOrWhiteSpace();
    }

    /// <summary>
    /// A wrong password for a verified account answers 401 as a problem body with the code
    /// <c>InvalidCredentials</c>, and sets no cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_WrongPassword_Returns401InvalidCredentialsAndNoCookie()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);

        Answer answer = await PostAsync(client: client, email: Email, password: WrongPassword);

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        answer.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// An address that has no account is answered exactly as a wrong password for an address that has one: the
    /// same status, the same media type, the same code, the same members of the body and the same set of answer
    /// header names, and no cookie. So no answer of sign-in tells whether an address has an account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_UnknownAddress_AnswersExactlyAsAWrongPassword()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);

        Answer wrong = await PostAsync(client: client, email: Email, password: WrongPassword);
        Answer unknown = await PostAsync(client: client, email: OtherEmail, password: WrongPassword);

        ShouldBeProblem(answer: wrong, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        unknown.StatusCode.ShouldBe(expected: wrong.StatusCode);
        unknown.MediaType.ShouldBe(expected: wrong.MediaType);
        unknown.Code().ShouldBe(expected: wrong.Code());
        unknown.MemberNames().ShouldBe(expected: wrong.MemberNames());
        unknown.HeaderNames.ShouldBe(expected: wrong.HeaderNames);
        unknown.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// The right password of an account whose address is not verified answers 403 as a problem body with the
    /// code <c>EmailNotVerified</c>, and sets no cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_UnverifiedAccountRightPassword_Returns403EmailNotVerifiedAndNoCookie()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);

        Answer answer = await PostAsync(client: client, email: Email, password: TestAccounts.Password);

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.Forbidden, code: "EmailNotVerified");
        answer.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// A wrong password for an account whose address is not verified answers the same 401 with the code
    /// <c>InvalidCredentials</c> as for anybody: "not verified" is told only after the right password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_UnverifiedAccountWrongPassword_Returns401InvalidCredentials()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);

        Answer answer = await PostAsync(client: client, email: Email, password: WrongPassword);

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        answer.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// An empty address, an address of blanks only, or an empty password answers 400 as a problem body with the
    /// code <c>ValidationFailed</c> and one field error <c>Required</c> on that field, and sets no cookie.
    /// </summary>
    /// <param name="email">The address of the request.</param>
    /// <param name="password">The password of the request.</param>
    /// <param name="field">The member of the body the field error names.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("", TestAccounts.Password, "email")]
    [InlineData("   ", TestAccounts.Password, "email")]
    [InlineData(Email, "", "password")]
    public async Task PostSignIn_EmptyAddressOrPassword_Returns400WithRequired(
            string email,
            string password,
            string field)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);

        Answer answer = await PostAsync(client: client, email: email, password: password);

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.BadRequest, code: "ValidationFailed");
        answer.FieldErrors().ShouldBe(expected: [$"{field}:Required"]);
        answer.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// After five wrong passwords in a row an account is locked, and the right password is then answered exactly
    /// as a try for an address without an account: 401 as a problem body with the code
    /// <c>InvalidCredentials</c>, no <c>Retry-After</c> header and no cookie, with the same members of the body
    /// and the same answer headers, names and values. The stored end of the lock is later than the system clock
    /// after both answers, so the account was locked when it was answered.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_LockedAccountRightPassword_AnswersExactlyAsAnUnknownAddress()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);

        HttpStatusCode[] wrong = await PostWrongAsync(client: client, times: FailuresThatLock);
        Answer locked = await PostAsync(client: client, email: Email, password: TestAccounts.Password);
        Answer unknown = await PostAsync(client: client, email: OtherEmail, password: TestAccounts.Password);
        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        StoredAccount account = await ReadAccountAsync(factory: factory, accountId: accountId);

        wrong.ShouldAllBe(elementPredicate: status => status == HttpStatusCode.Unauthorized);
        ShouldBeProblem(answer: locked, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        ShouldAnswerAlike(answer: locked, other: unknown);
        account.LockoutEnd.ShouldNotBeNull().ShouldBeGreaterThan(expected: now);
    }

    /// <summary>
    /// A client that sent none of the wrong passwords cannot tell the locked account from an unknown address
    /// either. On a host with the sign-in limit of the product, five tries per client address, one client locks
    /// an account with five wrong passwords. A second client, at another address and with all its permits, then
    /// sends the right password of that account and a try for an address without an account: both answer 401
    /// with the code <c>InvalidCredentials</c>, no <c>Retry-After</c> header, and the same body members and
    /// answer headers, names and values.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_AccountLockedByAnotherClient_AnswersExactlyAsAnUnknownAddress()
    {
        await using var shared = new ResumeApiFactory(testServices: ClientAddress.AddTo);
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(key: SignInPermitLimitKey, value: "5"));
        using HttpClient setup = factory.CreateClient();
        using HttpClient first = ClientAddress.CreateClient(factory: factory, address: FirstClientAddress);
        using HttpClient second = ClientAddress.CreateClient(factory: factory, address: SecondClientAddress);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: setup, email: Email);

        HttpStatusCode[] wrong = await PostWrongAsync(client: first, times: FailuresThatLock);
        Answer locked = await PostAsync(client: second, email: Email, password: TestAccounts.Password);
        Answer unknown = await PostAsync(client: second, email: OtherEmail, password: TestAccounts.Password);
        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        StoredAccount account = await ReadAccountAsync(factory: factory, accountId: accountId);

        wrong.ShouldAllBe(elementPredicate: status => status == HttpStatusCode.Unauthorized);
        ShouldBeProblem(answer: locked, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        ShouldAnswerAlike(answer: locked, other: unknown);
        account.LockoutEnd.ShouldNotBeNull().ShouldBeGreaterThan(expected: now);
    }

    /// <summary>
    /// A client that splits its tries cannot tell the locked account from an unknown address either. The host
    /// lets one client try five times in three seconds and locks an account for two seconds. Four wrong
    /// passwords use four permits; the test waits in real time for one and a half windows, so that every permit
    /// is back also when the limiter moves a segment of its window late, and the fifth wrong password then
    /// locks the account while the client still has permits. The right
    /// password of the locked account and a try for an address without an account both answer 401 with the code
    /// <c>InvalidCredentials</c>, no <c>Retry-After</c> header, and the same body members and answer headers,
    /// names and values. The stored end of the lock is later than the system clock after both answers.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_FifthWrongPasswordAfterThePermitsReturned_AnswersExactlyAsAnUnknownAddress()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(key: LockoutDurationKey, value: "00:00:02"),
                Setting(key: SignInPermitLimitKey, value: "5"),
                Setting(key: SignInWindowKey, value: "00:00:03"));
        using HttpClient client = factory.CreateClient();
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);

        HttpStatusCode[] firstTries = await PostWrongAsync(client: client, times: FailuresThatLock - 1);
        await Task.Delay(delay: _longerThanTheSplitWindow, cancellationToken: Token);
        HttpStatusCode[] lastTry = await PostWrongAsync(client: client, times: 1);
        Answer locked = await PostAsync(client: client, email: Email, password: TestAccounts.Password);
        Answer unknown = await PostAsync(client: client, email: OtherEmail, password: TestAccounts.Password);
        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        StoredAccount account = await ReadAccountAsync(factory: factory, accountId: accountId);

        firstTries.ShouldAllBe(elementPredicate: status => status == HttpStatusCode.Unauthorized);
        lastTry.ShouldBe(expected: [HttpStatusCode.Unauthorized]);
        ShouldBeProblem(answer: locked, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        ShouldAnswerAlike(answer: locked, other: unknown);
        account.LockoutEnd.ShouldNotBeNull().ShouldBeGreaterThan(expected: now);
    }

    /// <summary>
    /// The route is under the sign-in limit per client address: on a host whose limit is one request, the first
    /// call is answered by the route and the second answers 429 as a problem body with the code
    /// <c>RateLimited</c> and a <c>Retry-After</c> header, though its address and password are right.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_OverTheClientLimit_Returns429()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(key: SignInPermitLimitKey, value: "1"));
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);

        Answer first = await PostAsync(client: client, email: Email, password: WrongPassword);
        Answer second = await PostAsync(client: client, email: Email, password: TestAccounts.Password);

        first.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        ShouldBeProblem(answer: second, statusCode: HttpStatusCode.TooManyRequests, code: "RateLimited");
        second.RetryAfterSeconds().ShouldBeGreaterThan(expected: 0);
        second.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// The limit per client address holds a client that used up its tries for every address alike, and for
    /// longer than an account stays locked. The host locks an account for two seconds and lets one client try
    /// five times in six seconds. Five wrong passwords for a verified account answer 401 each. Then the right
    /// password for that account and a try for an unknown address both answer 429 with the code
    /// <c>RateLimited</c> and equal answer headers, names and values, the <c>Retry-After</c> header among them:
    /// the limit of the client answers, not the account. The try for the unknown address is repeated every
    /// 100 ms until it answers 401 again: by then the limit has held the client for at least the shortest time
    /// it holds a spent permit, and the stored end of the lockout of the account is not later than the system
    /// clock. The test waits in real time and moves no clock.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_FiveWrongPasswordsInARow_LimitsTheClientForEveryAddressUntilTheLockoutEnded()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(key: LockoutDurationKey, value: "00:00:02"),
                Setting(key: SignInPermitLimitKey, value: "5"),
                Setting(key: SignInWindowKey, value: "00:00:06"));
        using HttpClient client = factory.CreateClient();
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);

        long startedAt = Stopwatch.GetTimestamp();
        HttpStatusCode[] wrong = await PostWrongAsync(client: client, times: FailuresThatLock);
        Answer locked = await PostAsync(client: client, email: Email, password: TestAccounts.Password);
        Answer unknown = await PostAsync(client: client, email: OtherEmail, password: TestAccounts.Password);
        Answer afterTheLimit = await RepeatWhileLimitedAsync(client: client, email: OtherEmail);
        TimeSpan held = Stopwatch.GetElapsedTime(startingTimestamp: startedAt);
        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        StoredAccount account = await ReadAccountAsync(factory: factory, accountId: accountId);

        wrong.ShouldAllBe(elementPredicate: status => status == HttpStatusCode.Unauthorized);
        ShouldBeProblem(answer: locked, statusCode: HttpStatusCode.TooManyRequests, code: "RateLimited");
        ShouldBeProblem(answer: unknown, statusCode: HttpStatusCode.TooManyRequests, code: "RateLimited");
        locked.RetryAfterSeconds().ShouldBeGreaterThan(expected: 0);
        unknown.RetryAfterSeconds().ShouldBeGreaterThan(expected: 0);
        unknown.Headers.ShouldBe(expected: locked.Headers);
        ShouldBeProblem(answer: afterTheLimit, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        held.ShouldBeGreaterThanOrEqualTo(
                expected: SignInLimitPolicy.EarliestReturnOfAPermit(window: _shortSignInWindow));
        account.LockoutEnd.ShouldNotBeNull().ShouldBeLessThanOrEqualTo(expected: now);
    }

    /// <summary>
    /// No answer of the route is a redirect: the answer of each case of this class has the expected status and
    /// no <c>Location</c> header.
    /// </summary>
    /// <param name="answerKind">The case that is asked for.</param>
    /// <param name="statusCode">The status the case answers.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(SignedIn, HttpStatusCode.NoContent)]
    [InlineData(WrongPasswordGiven, HttpStatusCode.Unauthorized)]
    [InlineData(UnknownAddress, HttpStatusCode.Unauthorized)]
    [InlineData(NotVerified, HttpStatusCode.Forbidden)]
    [InlineData(EmptyFields, HttpStatusCode.BadRequest)]
    [InlineData(LockedAccount, HttpStatusCode.Unauthorized)]
    [InlineData(OverTheLimit, HttpStatusCode.TooManyRequests)]
    public async Task PostSignIn_AnyAnswer_HasNoLocationHeader(string answerKind, HttpStatusCode statusCode)
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(
                        key: SignInPermitLimitKey,
                        value: string.Equals(a: answerKind, b: OverTheLimit, comparisonType: StringComparison.Ordinal)
                                ? "1"
                                : "100000"));
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignUpAsync(client: client, email: UnverifiedEmail);

        Answer answer = await AnswerOfAsync(client: client, answerKind: answerKind);

        answer.StatusCode.ShouldBe(expected: statusCode);
        answer.HeaderNames.Contains(value: "Location", comparer: StringComparer.OrdinalIgnoreCase).ShouldBeFalse();
    }

    /// <summary>
    /// A host whose setting <c>Session:Lifetime</c> is zero does not start, and the one failure it reports names
    /// that setting: a session cannot be given no lifetime by a wrong number.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateClient_LifetimeZero_FailsAndNamesTheSetting()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = WithSettings(
                shared: shared,
                Setting(key: SessionLifetimeKey, value: "00:00:00"));

        OptionsValidationException exception = Should.Throw<OptionsValidationException>(
                actual: () => factory.CreateClient());

        exception.Failures.ShouldHaveSingleItem().ShouldContain(
                expected: SessionLifetimeKey,
                caseSensitivity: Case.Sensitive);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string EmailInAnotherCase = "aDA.lOVELACE@eXAMPLE.TEST";
    private const string OtherEmail = "alan.turing@example.test";
    private const string UnverifiedEmail = "grace.hopper@example.test";
    private const string WrongPassword = "Wrong-Password-No-002";
    private const string HttpsAddress = "https://localhost";
    private const string CookieName = "rc_session";
    private const string ProblemMediaType = "application/problem+json";
    private const string SetCookieHeader = "Set-Cookie";
    private const string RetryAfterHeader = "Retry-After";
    private const string SignInPermitLimitKey = "RateLimits:SignIn:PermitLimit";
    private const string SignInWindowKey = "RateLimits:SignIn:Window";
    private const string LockoutDurationKey = "Account:LockoutDuration";
    private const string SessionLifetimeKey = "Session:Lifetime";
    private const string FirstClientAddress = "192.0.2.1";
    private const string SecondClientAddress = "192.0.2.2";
    private const string TraceIdMember = "traceId";
    private const int FailuresThatLock = 5;

    private const string SignedIn = "the right password of a verified account";
    private const string WrongPasswordGiven = "a wrong password";
    private const string UnknownAddress = "an address without an account";
    private const string NotVerified = "the right password of an account that is not verified";
    private const string EmptyFields = "an empty address and an empty password";
    private const string LockedAccount = "the right password of a locked account";
    private const string OverTheLimit = "a call over the limit of the client";

    private static readonly TimeSpan _leastLifetime = TimeSpan.FromDays(days: 29);
    private static readonly TimeSpan _greatestLifetime = TimeSpan.FromDays(days: 31);
    private static readonly TimeSpan _shortSignInWindow = TimeSpan.FromSeconds(seconds: 6);
    private static readonly TimeSpan _longerThanTheSplitWindow = TimeSpan.FromMilliseconds(milliseconds: 4500);
    private static readonly TimeSpan _betweenTries = TimeSpan.FromMilliseconds(milliseconds: 100);
    private static readonly TimeSpan _longestWait = TimeSpan.FromSeconds(seconds: 10);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static KeyValuePair<string, string> Setting(string key, string value)
    {
        return KeyValuePair.Create(key: key, value: value);
    }

    private static WebApplicationFactory<Program> WithSettings(
            ResumeApiFactory shared,
            params KeyValuePair<string, string>[] settings)
    {
        return shared.WithWebHostBuilder(configuration: builder =>
        {
            foreach (KeyValuePair<string, string> setting in settings)
            {
                builder.UseSetting(key: setting.Key, value: setting.Value);
            }
        });
    }

    private static void ShouldBeProblem(Answer answer, HttpStatusCode statusCode, string code)
    {
        answer.StatusCode.ShouldBe(expected: statusCode);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        answer.Code().ShouldBe(expected: code);
        TextOf(node: answer.Body()["traceId"]).ShouldNotBeNullOrWhiteSpace();
        answer.Body().ContainsKey(propertyName: "detail").ShouldBeFalse();
    }

    private static void ShouldAnswerAlike(Answer answer, Answer other)
    {
        other.StatusCode.ShouldBe(expected: answer.StatusCode);
        other.MediaType.ShouldBe(expected: answer.MediaType);
        other.BodyWithoutTheTraceId().ShouldBe(expected: answer.BodyWithoutTheTraceId());
        other.Headers.ShouldBe(expected: answer.Headers);
        answer.HeaderNames.Contains(value: RetryAfterHeader, comparer: StringComparer.OrdinalIgnoreCase)
                .ShouldBeFalse();
        answer.SetCookies.ShouldBeEmpty();
        other.SetCookies.ShouldBeEmpty();
    }

    private static string? TextOf(JsonNode? node)
    {
        return node?.GetValue<string>();
    }

    private static string[] HeadersOf(HttpResponseMessage response)
    {
        IEnumerable<KeyValuePair<string, IEnumerable<string>>> headers = response.Headers
                .Concat(second: response.Content.Headers);
        return
        [
            .. headers
                    .Select(selector: header => $"{header.Key}: {string.Join(separator: ", ", values: header.Value)}")
                    .Order(comparer: StringComparer.OrdinalIgnoreCase),
        ];
    }

    private static string[] ValuesOf(HttpResponseMessage response, string header)
    {
        return response.Headers.TryGetValues(name: header, values: out IEnumerable<string>? values)
                ? [.. values]
                : [];
    }

    private static async Task<Answer> PostAsync(HttpClient client, string email, string password)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSignIn,
                value: new SignInRequestDto(email: email, password: password),
                cancellationToken: Token);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        IEnumerable<string> headerNames = response.Headers
                .Select(selector: header => header.Key)
                .Concat(second: response.Content.Headers.Select(selector: header => header.Key));
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                text: text,
                headerNames: [.. headerNames.Order(comparer: StringComparer.OrdinalIgnoreCase)],
                headers: HeadersOf(response: response),
                setCookies: ValuesOf(response: response, header: SetCookieHeader),
                retryAfter: ValuesOf(response: response, header: RetryAfterHeader));
    }

    private static async Task<HttpStatusCode[]> PostWrongAsync(HttpClient client, int times)
    {
        List<HttpStatusCode> statuses = [];
        for (int index = 0; index < times; index++)
        {
            Answer answer = await PostAsync(client: client, email: Email, password: WrongPassword);
            statuses.Add(item: answer.StatusCode);
        }

        return [.. statuses];
    }

    private static async Task<Answer> RepeatWhileLimitedAsync(HttpClient client, string email)
    {
        long startedAt = Stopwatch.GetTimestamp();
        Answer answer = await PostAsync(client: client, email: email, password: TestAccounts.Password);
        while (answer.StatusCode == HttpStatusCode.TooManyRequests
                && Stopwatch.GetElapsedTime(startingTimestamp: startedAt) < _longestWait)
        {
            await Task.Delay(delay: _betweenTries, cancellationToken: Token);
            answer = await PostAsync(client: client, email: email, password: TestAccounts.Password);
        }

        return answer;
    }

    private static async Task<Answer> AnswerOfAsync(HttpClient client, string answerKind)
    {
        if (string.Equals(a: answerKind, b: LockedAccount, comparisonType: StringComparison.Ordinal))
        {
            _ = await PostWrongAsync(client: client, times: FailuresThatLock);
        }

        if (string.Equals(a: answerKind, b: OverTheLimit, comparisonType: StringComparison.Ordinal))
        {
            _ = await PostAsync(client: client, email: Email, password: WrongPassword);
        }

        return answerKind switch
        {
            SignedIn or LockedAccount or OverTheLimit => await PostAsync(
                    client: client,
                    email: Email,
                    password: TestAccounts.Password),
            WrongPasswordGiven => await PostAsync(client: client, email: Email, password: WrongPassword),
            UnknownAddress => await PostAsync(client: client, email: OtherEmail, password: TestAccounts.Password),
            NotVerified => await PostAsync(client: client, email: UnverifiedEmail, password: TestAccounts.Password),
            EmptyFields => await PostAsync(client: client, email: string.Empty, password: string.Empty),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(answerKind)),
        };
    }

    private static async Task<StoredAccount> ReadAccountAsync(WebApplicationFactory<Program> factory, Guid accountId)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<StoredAccount>().AsNoTracking().SingleAsync(
                predicate: account => account.Id == accountId,
                cancellationToken: Token);
    }

    private sealed class Answer
    {
        internal Answer(
                HttpStatusCode statusCode,
                string? mediaType,
                string text,
                IReadOnlyList<string> headerNames,
                IReadOnlyList<string> headers,
                IReadOnlyList<string> setCookies,
                IReadOnlyList<string> retryAfter)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            Text = text;
            HeaderNames = headerNames;
            Headers = headers;
            SetCookies = setCookies;
            _retryAfter = retryAfter;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal string Text { get; }

        internal IReadOnlyList<string> HeaderNames { get; }

        internal IReadOnlyList<string> Headers { get; }

        internal IReadOnlyList<string> SetCookies { get; }

        internal JsonObject Body()
        {
            var body = JsonNode.Parse(json: Text);
            body.ShouldNotBeNull();
            return body.AsObject();
        }

        internal string? Code()
        {
            return TextOf(node: Body()["code"]);
        }

        internal string BodyWithoutTheTraceId()
        {
            JsonObject body = Body();
            body.Remove(propertyName: TraceIdMember).ShouldBeTrue();
            return body.ToJsonString();
        }

        internal string[] MemberNames()
        {
            return [.. Body().Select(selector: member => member.Key).Order(comparer: StringComparer.Ordinal)];
        }

        internal string[] FieldErrors()
        {
            IEnumerable<JsonObject> items = Body()["errors"] is JsonArray array ? array.OfType<JsonObject>() : [];
            return [.. items.Select(selector: item => $"{TextOf(node: item["field"])}:{TextOf(node: item["code"])}")];
        }

        internal int RetryAfterSeconds()
        {
            string value = _retryAfter.ShouldHaveSingleItem();
            int.TryParse(
                    s: value,
                    style: NumberStyles.None,
                    provider: CultureInfo.InvariantCulture,
                    result: out int seconds).ShouldBeTrue(customMessage: value);
            return seconds;
        }

        internal SessionCookie Cookie()
        {
            var cookie = new SessionCookie(header: SetCookies.ShouldHaveSingleItem());
            cookie.Name.ShouldBe(expected: CookieName);
            return cookie;
        }

        private readonly IReadOnlyList<string> _retryAfter;
    }

    private sealed class SessionCookie
    {
        internal SessionCookie(string header)
        {
            string[] parts = header.Split(separator: ';', options: StringSplitOptions.TrimEntries);
            (Name, Value) = Pair(part: parts[0]);
            _attributes = parts.Skip(count: 1).Select(selector: Pair).ToDictionary(
                    keySelector: pair => pair.Name,
                    elementSelector: pair => pair.Value,
                    comparer: StringComparer.OrdinalIgnoreCase);
        }

        internal string Name { get; }

        internal string Value { get; }

        internal bool Has(string attribute)
        {
            return _attributes.ContainsKey(key: attribute);
        }

        internal string? ValueOf(string attribute)
        {
            return _attributes.TryGetValue(key: attribute, value: out string? value) ? value : null;
        }

        internal DateTimeOffset Expires()
        {
            return DateTimeOffset.Parse(
                    input: ValueOf(attribute: "expires").ShouldNotBeNull(),
                    formatProvider: CultureInfo.InvariantCulture,
                    styles: DateTimeStyles.AssumeUniversal);
        }

        private readonly Dictionary<string, string> _attributes;

        private static (string Name, string Value) Pair(string part)
        {
            int equals = part.IndexOf(value: '=', comparisonType: StringComparison.Ordinal);
            return equals < 0
                    ? (Name: part, Value: string.Empty)
                    : (Name: part[..equals], Value: part[(equals + 1)..]);
        }
    }
}
