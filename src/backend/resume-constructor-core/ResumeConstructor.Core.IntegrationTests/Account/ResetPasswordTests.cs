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
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of the route that sets a new password with a reset link, on the real host, with the link a user
/// gets: each test asks for the link through the forgot-password route, reads the caught reset e-mail and sends
/// the account id and the token of its link with a new password, as the reset page of the app does. The right
/// link answers 204 once: the new password signs in, the old one does not, and the same link and every older
/// link are refused from then on. A new password that breaks the rules answers 400 on <c>newPassword</c> and
/// leaves the link usable. A link that is wrong in any way gets one answer, 400 with the code
/// <c>LinkInvalid</c>. No answer signs anybody in. A reset that set the password signs the browser that did it
/// out by its answer, which deletes the session cookie, and every other session of the account ends at its
/// first call after the stamp check interval.
/// </summary>
public sealed class ResetPasswordTests
{
    /// <summary>
    /// The account id and the token of the link of the caught reset e-mail, with a new password, answer 204
    /// with no body. The old password then answers 401, and the new one signs in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostReset_LinkOfTheCaughtMail_Returns204AndTheNewPasswordSignsIn()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        MailLink.Target link = await AskForALinkAsync(folder: factory.MailFolder, client: client, email: Email);

        Answer answer = await PostResetAsync(client: client, link: link, newPassword: NewPassword);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        Answer withTheOld = await PostSignInAsync(client: client, email: Email, password: TestAccounts.Password);
        ShouldBeProblem(answer: withTheOld, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        Answer withTheNew = await PostSignInAsync(client: client, email: Email, password: NewPassword);
        withTheNew.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// The link works once: the same link used again, with another password, answers 400 with the code
    /// <c>LinkInvalid</c>, and the password stays as the first use set it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostReset_SameLinkAgain_Returns400LinkInvalidAndKeepsThePassword()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        MailLink.Target link = await AskForALinkAsync(folder: factory.MailFolder, client: client, email: Email);
        Answer first = await PostResetAsync(client: client, link: link, newPassword: NewPassword);

        Answer second = await PostResetAsync(client: client, link: link, newPassword: ThirdPassword);

        first.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        ShouldBeProblem(answer: second, statusCode: HttpStatusCode.BadRequest, code: "LinkInvalid");
        second.Body().ContainsKey(propertyName: "errors").ShouldBeFalse();
        Answer withTheThird = await PostSignInAsync(client: client, email: Email, password: ThirdPassword);
        ShouldBeProblem(answer: withTheThird, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        Answer withTheNew = await PostSignInAsync(client: client, email: Email, password: NewPassword);
        withTheNew.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// A link that is wrong in one way answers 400 as a problem body with the code <c>LinkInvalid</c> and no
    /// field errors, and the answer is the answer of every other wrong link: the same status, the same media
    /// type, the same header names and the same body but for the trace id. The ways are a changed token, the
    /// token of another account, the id of no account, an id that is no id, an empty id, an empty token and the
    /// verification token of the same account. No wrong link sets a password: both accounts still sign in with
    /// the password they had.
    /// </summary>
    /// <param name="wrongLink">The way the link of the test is wrong.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(ChangedToken)]
    [InlineData(TokenOfAnotherAccount)]
    [InlineData(UnknownAccount)]
    [InlineData(IdThatIsNoId)]
    [InlineData(EmptyId)]
    [InlineData(EmptyToken)]
    [InlineData(VerificationToken)]
    public async Task PostReset_WrongLink_Returns400LinkInvalid(string wrongLink)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        Dictionary<string, JsonObject> wrongLinks = await WrongLinksAsync(factory: factory, client: client);

        Answer answer = await PostAsync(
                client: client,
                route: ApiRoutes.AccountResetPassword,
                body: wrongLinks[wrongLink]);

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.BadRequest, code: "LinkInvalid");
        answer.Body().ContainsKey(propertyName: "errors").ShouldBeFalse();
        foreach (KeyValuePair<string, JsonObject> other in wrongLinks)
        {
            Answer forOther = await PostAsync(
                    client: client,
                    route: ApiRoutes.AccountResetPassword,
                    body: other.Value);
            forOther.StatusCode.ShouldBe(expected: answer.StatusCode, customMessage: other.Key);
            forOther.MediaType.ShouldBe(expected: answer.MediaType, customMessage: other.Key);
            forOther.HeaderNames.ShouldBe(expected: answer.HeaderNames, customMessage: other.Key);
            forOther.MemberNames().ShouldBe(expected: answer.MemberNames(), customMessage: other.Key);
            forOther.TextWithoutTheTraceId().ShouldBe(
                    expected: answer.TextWithoutTheTraceId(),
                    customMessage: other.Key);
        }

        foreach (string email in new[] { Email, OtherEmail })
        {
            Answer signIn = await PostSignInAsync(client: client, email: email, password: TestAccounts.Password);
            signIn.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent, customMessage: email);
        }
    }

    /// <summary>
    /// A new password that breaks the password rules answers 400 as a problem body with the code
    /// <c>ValidationFailed</c> and one field error on <c>newPassword</c>: <c>Required</c> for an empty one,
    /// <c>TooShort</c> with the least length for eleven characters and <c>TooLong</c> with the greatest length
    /// for 129. The rules are checked before the link, so the link is not spent: the same link then sets a good
    /// password.
    /// </summary>
    /// <param name="length">The length of the new password of the request.</param>
    /// <param name="error">The field error the answer must carry: the field, the code and the limit.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(0, "newPassword:Required:")]
    [InlineData(11, "newPassword:TooShort:12")]
    [InlineData(129, "newPassword:TooLong:128")]
    public async Task PostReset_BadNewPassword_Returns400OnNewPasswordAndKeepsTheLink(int length, string error)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        MailLink.Target link = await AskForALinkAsync(folder: factory.MailFolder, client: client, email: Email);

        Answer answer = await PostResetAsync(
                client: client,
                link: link,
                newPassword: new string(c: 'p', count: length));

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.BadRequest, code: "ValidationFailed");
        answer.FieldErrors().ShouldBe(expected: [error]);
        Answer withTheOld = await PostSignInAsync(client: client, email: Email, password: TestAccounts.Password);
        withTheOld.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        Answer again = await PostResetAsync(client: client, link: link, newPassword: NewPassword);
        again.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        Answer withTheNew = await PostSignInAsync(client: client, email: Email, password: NewPassword);
        withTheNew.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// No answer of the route signs anybody in. A client with no session gets each of the three answers: 204
    /// for the right link, 400 for a new password that is too short and 400 for a wrong link. The two 400 set
    /// no cookie, and the 204 carries only the header that deletes <c>rc_session</c>, with an empty value and an
    /// expiry in the past. The client reads as signed out afterwards: a link that somebody else opens gives no
    /// session.
    /// </summary>
    /// <param name="request">Which of the three requests the test sends.</param>
    /// <param name="statusCode">The status the answer must have.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(TheRightLink, HttpStatusCode.NoContent)]
    [InlineData(ABadPassword, HttpStatusCode.BadRequest)]
    [InlineData(ChangedToken, HttpStatusCode.BadRequest)]
    public async Task PostReset_AnyAnswer_IssuesNoSessionCookie(string request, HttpStatusCode statusCode)
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        MailLink.Target link = await AskForALinkAsync(folder: factory.MailFolder, client: client, email: Email);
        JsonObject body = request switch
        {
            TheRightLink => Body(accountId: link.AccountIdText, token: link.Token, newPassword: NewPassword),
            ABadPassword => Body(accountId: link.AccountIdText, token: link.Token, newPassword: ShortPassword),
            _ => Body(accountId: link.AccountIdText, token: Changed(token: link.Token), newPassword: NewPassword),
        };

        Answer answer = await PostAsync(client: client, route: ApiRoutes.AccountResetPassword, body: body);

        answer.StatusCode.ShouldBe(expected: statusCode);
        if (statusCode == HttpStatusCode.NoContent)
        {
            ShouldDeleteTheSessionCookie(answer: answer);
        }
        else
        {
            answer.SetCookies.ShouldBeEmpty();
        }

        (await SessionStateAsync(client: client)).ShouldBe(expected: SignedOut);
        (await PutLanguageAsync(client: client)).StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
    }

    /// <summary>
    /// A signed-in browser that resets the password is signed out by the answer. A new password that is too
    /// short answers 400, sets no cookie and leaves the browser signed in. The good one answers 204 with the
    /// header that deletes <c>rc_session</c>; the browser then reads as signed out, and the language route,
    /// which needs a session, answers 401. The stamp check has no part in it: the cookie is seconds old.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostReset_SignedInClient_DeletesTheCookieAndReadsSignedOut()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);
        MailLink.Target link = await AskForALinkAsync(folder: factory.MailFolder, client: client, email: Email);
        Answer refused = await PostResetAsync(client: client, link: link, newPassword: ShortPassword);
        string? stateAfterTheRefusal = await SessionStateAsync(client: client);

        Answer answer = await PostResetAsync(client: client, link: link, newPassword: NewPassword);
        string? state = await SessionStateAsync(client: client);
        Answer language = await PutLanguageAsync(client: client);

        ShouldBeProblem(answer: refused, statusCode: HttpStatusCode.BadRequest, code: "ValidationFailed");
        refused.SetCookies.ShouldBeEmpty();
        stateAfterTheRefusal.ShouldBe(expected: SignedIn);
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        ShouldDeleteTheSessionCookie(answer: answer);
        state.ShouldBe(expected: SignedOut);
        ShouldBeProblem(answer: language, statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
    }

    /// <summary>
    /// The sign-out of the browser that did the reset comes from the route and not from the stamp check. On a
    /// host whose stamp check interval is forty days, so no check is due, two clients are signed in to the
    /// account. After the reset by the first client, the first reads as signed out at once, and the second
    /// still reads as signed in: its session ends only at its stamp check.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostReset_StampCheckNotDue_SignsOutOnlyTheClientThatDidIt()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = shared.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: "Session:StampCheckInterval", value: FortyDays));
        using HttpClient first = factory.CreateClient();
        using HttpClient second = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: first, email: Email);
        await TestAccounts.SignInAsync(client: first, email: Email);
        await TestAccounts.SignInAsync(client: second, email: Email);
        MailLink.Target link = await AskForALinkAsync(folder: shared.MailFolder, client: first, email: Email);

        Answer answer = await PostResetAsync(client: first, link: link, newPassword: NewPassword);
        string? stateOfFirst = await SessionStateAsync(client: first);
        string? stateOfSecond = await SessionStateAsync(client: second);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        ShouldDeleteTheSessionCookie(answer: answer);
        stateOfFirst.ShouldBe(expected: SignedOut);
        stateOfSecond.ShouldBe(expected: SignedIn);
    }

    /// <summary>
    /// A reset ends the sessions of the other browsers through the security stamp, on a test clock. A browser
    /// is signed in, and another browser, with no session, resets the password. One second before the stamp
    /// check interval of five minutes has passed since the sign-in, the older session still reads as signed in.
    /// At the interval it reads as signed out, and the language route answers 401. The test sends the cookie of
    /// the older session itself.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostReset_OlderSession_IsSignedOutAfterTheCheckInterval()
    {
        var clock = new TestClock(now: _start);
        await using var factory = new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
        using HttpClient client = factory.CreateClient(
                options: new WebApplicationFactoryClientOptions { HandleCookies = false });
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        Answer signIn = await PostSignInAsync(client: client, email: Email, password: TestAccounts.Password);
        string cookie = SessionCookieOf(answer: signIn);
        MailLink.Target link = await AskForALinkAsync(folder: factory.MailFolder, client: client, email: Email);
        Answer reset = await PostResetAsync(client: client, link: link, newPassword: NewPassword);
        clock.Advance(by: _stampCheckInterval - _oneSecond);
        string? stateBeforeTheCheck = await SessionStateAsync(client: client, cookie: cookie);
        clock.Advance(by: _oneSecond);

        string? state = await SessionStateAsync(client: client, cookie: cookie);
        Answer language = await PutLanguageAsync(client: client, cookie: cookie);

        reset.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        stateBeforeTheCheck.ShouldBe(expected: SignedIn);
        state.ShouldBe(expected: SignedOut);
        ShouldBeProblem(answer: language, statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
    }

    /// <summary>
    /// A reset verifies the address, because the link reached that mailbox. An account that is not verified
    /// cannot sign in: the right password answers 403. After the reset its address is stored as verified, and
    /// the new password signs in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostReset_UnverifiedAccount_CanSignInAfterwards()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);
        Answer before = await PostSignInAsync(client: client, email: Email, password: TestAccounts.Password);
        MailLink.Target link = await AskForALinkAsync(folder: factory.MailFolder, client: client, email: Email);

        Answer answer = await PostResetAsync(client: client, link: link, newPassword: NewPassword);

        ShouldBeProblem(answer: before, statusCode: HttpStatusCode.Forbidden, code: "EmailNotVerified");
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        (await ReadAccountsAsync(services: factory.Services)).ShouldHaveSingleItem().EmailConfirmed.ShouldBeTrue();
        Answer withTheNew = await PostSignInAsync(client: client, email: Email, password: NewPassword);
        withTheNew.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// A reset unlocks a locked account. Five sign-ins with a wrong password lock the account, so the right
    /// password answers 401, as a wrong one does. After the reset the new password signs in at once, with no
    /// wait for the lock to end.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostReset_LockedAccount_CanSignInAtOnce()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        for (int attempt = 0; attempt < FailedSignInsToALock; attempt++)
        {
            Answer wrong = await PostSignInAsync(client: client, email: Email, password: WrongPassword);
            wrong.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        }

        Answer locked = await PostSignInAsync(client: client, email: Email, password: TestAccounts.Password);
        MailLink.Target link = await AskForALinkAsync(folder: factory.MailFolder, client: client, email: Email);

        Answer answer = await PostResetAsync(client: client, link: link, newPassword: NewPassword);

        locked.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        Answer withTheNew = await PostSignInAsync(client: client, email: Email, password: NewPassword);
        withTheNew.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// The use of one link ends every other link of the account. Two reset e-mails are caught; the link of the
    /// first sets a password, and the link of the second then answers 400 with the code <c>LinkInvalid</c> and
    /// changes nothing.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostReset_SecondLinkAfterTheFirstWasUsed_IsLinkInvalid()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        MailLink.Target first = await AskForALinkAsync(folder: factory.MailFolder, client: client, email: Email);
        await PostForgotAsync(client: client, email: Email);
        MailLink.Target[] both = await WaitForResetLinksAsync(folder: factory.MailFolder, recipient: Email, count: 2);
        MailLink.Target second = both.Single(predicate: link => !IsSame(first: link.Token, second: first.Token));
        Answer withTheFirst = await PostResetAsync(client: client, link: first, newPassword: NewPassword);

        Answer withTheSecond = await PostResetAsync(client: client, link: second, newPassword: ThirdPassword);

        withTheFirst.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        ShouldBeProblem(answer: withTheSecond, statusCode: HttpStatusCode.BadRequest, code: "LinkInvalid");
        Answer withTheNew = await PostSignInAsync(client: client, email: Email, password: NewPassword);
        withTheNew.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// The right link sent without the request header of the app answers 400 with the code
    /// <c>RequestHeaderMissing</c> and sets no password: the old password still signs in. The header check
    /// comes before the route.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostReset_WithoutTheRequestHeader_Returns400RequestHeaderMissing()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        MailLink.Target link = await AskForALinkAsync(folder: factory.MailFolder, client: client, email: Email);
        using HttpClient withoutTheHeader = factory.CreateClient();
        withoutTheHeader.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();

        Answer answer = await PostResetAsync(client: withoutTheHeader, link: link, newPassword: NewPassword);

        ShouldBeProblem(answer: answer, statusCode: HttpStatusCode.BadRequest, code: "RequestHeaderMissing");
        Answer withTheOld = await PostSignInAsync(client: client, email: Email, password: TestAccounts.Password);
        withTheOld.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// The route is under a limit per client address, with the numbers of the limit of the forgot-password
    /// route and a count of its own. On a host where that number is one request, the first use of a link is
    /// answered by the route, the second answers 429 as a problem body with the code <c>RateLimited</c> and a
    /// <c>Retry-After</c> header, and the first request for a reset e-mail still passes: the two routes do not
    /// share their permits.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostReset_OverTheClientLimit_Returns429WithRetryAfter()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> factory = shared.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(
                        key: "RateLimits:ForgotPassword:PermitLimit",
                        value: "1"));
        using HttpClient client = factory.CreateClient();
        JsonObject link = Body(
                accountId: Guid.NewGuid().ToString(format: IdFormat),
                token: "no-token",
                newPassword: NewPassword);

        Answer first = await PostAsync(client: client, route: ApiRoutes.AccountResetPassword, body: link);
        Answer second = await PostAsync(client: client, route: ApiRoutes.AccountResetPassword, body: link);
        Answer forgot = await PostAsync(
                client: client,
                route: ApiRoutes.AccountForgotPassword,
                body: new JsonObject { ["email"] = Email });

        ShouldBeProblem(answer: first, statusCode: HttpStatusCode.BadRequest, code: "LinkInvalid");
        ShouldBeProblem(answer: second, statusCode: HttpStatusCode.TooManyRequests, code: "RateLimited");
        second.HeaderNames.Contains(value: RetryAfterHeader, comparer: StringComparer.OrdinalIgnoreCase).ShouldBeTrue();
        forgot.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";
    private const string NewPassword = "Another-Password-No-002";
    private const string ThirdPassword = "A-Third-Password-No-003";
    private const string WrongPassword = "Not-The-Password-No-004";
    private const string ShortPassword = "too-short-1";
    private const string Spanish = "es";
    private const string ResetSubject = "Set a new password";
    private const string SignedIn = "SignedIn";
    private const string SignedOut = "SignedOut";
    private const string CookieName = "rc_session";
    private const string CookieHeader = "Cookie";
    private const string SetCookieHeader = "Set-Cookie";
    private const string RetryAfterHeader = "Retry-After";
    private const string ExpiresAttribute = "expires=";
    private const string ProblemMediaType = "application/problem+json";
    private const string TraceIdMember = "traceId";
    private const string IdFormat = "D";
    private const string FortyDays = "40.00:00:00";
    private const int FailedSignInsToALock = 5;
    private const int MailWaitSeconds = 30;

    private const string TheRightLink = "the right link";
    private const string ABadPassword = "a new password that is too short";
    private const string ChangedToken = "a changed token";
    private const string TokenOfAnotherAccount = "the token of another account";
    private const string UnknownAccount = "the id of no account";
    private const string IdThatIsNoId = "an id that is no id";
    private const string EmptyId = "an empty id";
    private const string EmptyToken = "an empty token";
    private const string VerificationToken = "the verification token of the same account";

    private static readonly TimeSpan _stampCheckInterval = TimeSpan.FromMinutes(minutes: 5);
    private static readonly TimeSpan _oneSecond = TimeSpan.FromSeconds(seconds: 1);
    private static readonly TimeSpan _mailPollInterval = TimeSpan.FromMilliseconds(milliseconds: 50);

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

    private static void ShouldBeProblem(Answer answer, HttpStatusCode statusCode, string code)
    {
        answer.StatusCode.ShouldBe(expected: statusCode);
        answer.MediaType.ShouldBe(expected: ProblemMediaType);
        TextOf(node: answer.Body()["code"]).ShouldBe(expected: code);
        TextOf(node: answer.Body()[TraceIdMember]).ShouldNotBeNullOrWhiteSpace();
        answer.Body().ContainsKey(propertyName: "detail").ShouldBeFalse();
    }

    /// <summary>
    /// The answer carries one <c>Set-Cookie</c> header, and it deletes the session cookie: the name with an
    /// empty value and an expiry in the past. So the answer gives the cookie no value.
    /// </summary>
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
        expiry.ShouldBeLessThan(expected: TimeProvider.System.GetUtcNow());
    }

    private static string SessionCookieOf(Answer answer)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        string pair = answer.SetCookies.ShouldHaveSingleItem().Split(separator: ';')[0];
        pair.ShouldStartWith(expected: $"{CookieName}=");
        string value = pair[(CookieName.Length + 1)..];
        value.ShouldNotBeNullOrWhiteSpace();
        return value;
    }

    private static string? TextOf(JsonNode? node)
    {
        return node?.GetValue<string>();
    }

    private static bool IsSame(string first, string second)
    {
        return string.Equals(a: first, b: second, comparisonType: StringComparison.Ordinal);
    }

    private static JsonObject Body(string accountId, string token, string newPassword)
    {
        return new JsonObject { ["accountId"] = accountId, ["token"] = token, ["newPassword"] = newPassword };
    }

    /// <summary>
    /// Changes one character in the middle of a token, so the text is still shaped like a token and is not the
    /// token that was sent.
    /// </summary>
    private static string Changed(string token)
    {
        int middle = token.Length / 2;
        char replacement = token[middle] == 'A' ? 'B' : 'A';
        return string.Concat(str0: token[..middle], str1: replacement.ToString(), str2: token[(middle + 1)..]);
    }

    private static async Task<Dictionary<string, JsonObject>> WrongLinksAsync(
            ResumeApiFactory factory,
            HttpClient client)
    {
        Guid ownId = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: Email);
        _ = await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: OtherEmail);
        MailLink.Target own = await AskForALinkAsync(folder: factory.MailFolder, client: client, email: Email);
        MailLink.Target other = await AskForALinkAsync(
                folder: factory.MailFolder,
                client: client,
                email: OtherEmail);
        string verificationToken = await CreateVerificationTokenAsync(factory: factory, accountId: ownId);
        string unknownId = Guid.NewGuid().ToString(format: IdFormat);
        string id = own.AccountIdText;
        return new Dictionary<string, JsonObject>(comparer: StringComparer.Ordinal)
        {
            [ChangedToken] = Body(accountId: id, token: Changed(token: own.Token), newPassword: NewPassword),
            [TokenOfAnotherAccount] = Body(accountId: id, token: other.Token, newPassword: NewPassword),
            [UnknownAccount] = Body(accountId: unknownId, token: own.Token, newPassword: NewPassword),
            [IdThatIsNoId] = Body(accountId: "not-an-id", token: own.Token, newPassword: NewPassword),
            [EmptyId] = Body(accountId: string.Empty, token: own.Token, newPassword: NewPassword),
            [EmptyToken] = Body(accountId: id, token: string.Empty, newPassword: NewPassword),
            [VerificationToken] = Body(accountId: id, token: verificationToken, newPassword: NewPassword),
        };
    }

    private static async Task<string> CreateVerificationTokenAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore accounts = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        string? token = await accounts.CreateEmailVerificationTokenAsync(
                accountId: accountId,
                cancellationToken: Token);
        return token.ShouldNotBeNull();
    }

    private static async Task<StoredAccount[]> ReadAccountsAsync(IServiceProvider services)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<StoredAccount>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }

    /// <summary>
    /// Asks for a reset link as a user does and reads it: it posts the address to the forgot-password route and
    /// waits for the reset e-mail of the address. It is for the first request of an address in a test.
    /// </summary>
    private static async Task<MailLink.Target> AskForALinkAsync(string folder, HttpClient client, string email)
    {
        await PostForgotAsync(client: client, email: email);
        MailLink.Target[] links = await WaitForResetLinksAsync(folder: folder, recipient: email, count: 1);
        MailLink.Target link = links.ShouldHaveSingleItem();
        link.Path.ShouldBe(expected: "/reset-password");
        return link;
    }

    private static async Task PostForgotAsync(HttpClient client, string email)
    {
        Answer answer = await PostAsync(
                client: client,
                route: ApiRoutes.AccountForgotPassword,
                body: new JsonObject { ["email"] = email });
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// Waits until the folder holds the given number of reset e-mails for the recipient and reads their links.
    /// The wait is bounded, so a missing e-mail fails the test and never hangs it.
    /// </summary>
    private static async Task<MailLink.Target[]> WaitForResetLinksAsync(string folder, string recipient, int count)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(token: Token);
        bound.CancelAfter(delay: TimeSpan.FromSeconds(seconds: MailWaitSeconds));
        try
        {
            while (true)
            {
                MailLink.Target[] links =
                [
                    .. CaughtMail.ReadAll(folder: folder)
                            .Where(predicate: mail => IsSame(first: mail.Recipient, second: recipient)
                                    && IsSame(first: mail.Subject, second: ResetSubject))
                            .Select(selector: mail => MailLink.Parse(body: mail.Body)),
                ];
                if (links.Length >= count)
                {
                    return links;
                }

                await Task.Delay(delay: _mailPollInterval, cancellationToken: bound.Token);
            }
        }
        catch (OperationCanceledException exception) when (bound.IsCancellationRequested)
        {
            throw new TimeoutException(
                    message: $"The folder {folder} did not hold {count} reset e-mails for {recipient} in time.",
                    innerException: exception);
        }
    }

    private static Task<Answer> PostResetAsync(HttpClient client, MailLink.Target link, string newPassword)
    {
        return PostAsync(
                client: client,
                route: ApiRoutes.AccountResetPassword,
                body: Body(accountId: link.AccountIdText, token: link.Token, newPassword: newPassword));
    }

    private static Task<Answer> PostSignInAsync(HttpClient client, string email, string password)
    {
        return PostAsync(
                client: client,
                route: ApiRoutes.AccountSignIn,
                body: new JsonObject { ["email"] = email, ["password"] = password });
    }

    private static Task<Answer> PutLanguageAsync(HttpClient client, string? cookie = null)
    {
        return SendAsync(
                client: client,
                method: HttpMethod.Put,
                route: ApiRoutes.AccountLanguage,
                body: new JsonObject { ["language"] = Spanish },
                cookie: cookie);
    }

    private static async Task<string?> SessionStateAsync(HttpClient client, string? cookie = null)
    {
        Answer answer = await SendAsync(
                client: client,
                method: HttpMethod.Get,
                route: ApiRoutes.AccountSession,
                body: null,
                cookie: cookie);
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        return TextOf(node: answer.Body()["state"]);
    }

    private static Task<Answer> PostAsync(HttpClient client, string route, JsonObject body)
    {
        return SendAsync(client: client, method: HttpMethod.Post, route: route, body: body, cookie: null);
    }

    private static async Task<Answer> SendAsync(
            HttpClient client,
            HttpMethod method,
            string route,
            JsonObject? body,
            string? cookie)
    {
        using var request = new HttpRequestMessage(method: method, requestUri: route);
        if (body is not null)
        {
            request.Content = JsonContent.Create(inputValue: body);
        }

        if (cookie is not null)
        {
            request.Headers.Add(name: CookieHeader, value: $"{CookieName}={cookie}");
        }

        using HttpResponseMessage response = await client.SendAsync(request: request, cancellationToken: Token);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        IEnumerable<string> headerNames = response.Headers.Select(selector: header => header.Key)
                .Concat(second: response.Content.Headers.Select(selector: header => header.Key));
        bool hasCookies = response.Headers.TryGetValues(
                name: SetCookieHeader,
                values: out IEnumerable<string>? cookies);
        return new Answer(
                statusCode: response.StatusCode,
                mediaType: response.Content.Headers.ContentType?.MediaType,
                text: text,
                headerNames: [.. headerNames.Order(comparer: StringComparer.OrdinalIgnoreCase)],
                setCookies: hasCookies && cookies is not null ? [.. cookies] : []);
    }

    private sealed class Answer
    {
        internal Answer(
                HttpStatusCode statusCode,
                string? mediaType,
                string text,
                IReadOnlyList<string> headerNames,
                IReadOnlyList<string> setCookies)
        {
            StatusCode = statusCode;
            MediaType = mediaType;
            Text = text;
            HeaderNames = headerNames;
            SetCookies = setCookies;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? MediaType { get; }

        internal string Text { get; }

        internal IReadOnlyList<string> HeaderNames { get; }

        internal IReadOnlyList<string> SetCookies { get; }

        internal JsonObject Body()
        {
            var body = JsonNode.Parse(json: Text);
            body.ShouldNotBeNull();
            return body.AsObject();
        }

        internal string[] MemberNames()
        {
            return [.. Body().Select(selector: member => member.Key).Order(comparer: StringComparer.Ordinal)];
        }

        internal string TextWithoutTheTraceId()
        {
            JsonObject body = Body();
            body.Remove(propertyName: TraceIdMember).ShouldBeTrue();
            return body.ToJsonString();
        }

        /// <summary>
        /// Reads the field errors of a problem body, each as <c>field:code:limit</c>, with nothing after the
        /// second colon for an error that carries no limit.
        /// </summary>
        internal string[] FieldErrors()
        {
            IEnumerable<JsonObject> items = Body()["errors"] is JsonArray array ? array.OfType<JsonObject>() : [];
            return
            [
                .. items.Select(selector: item =>
                {
                    string limit = item["limit"] is JsonNode node
                            ? node.GetValue<int>().ToString(provider: CultureInfo.InvariantCulture)
                            : string.Empty;
                    return $"{TextOf(node: item["field"])}:{TextOf(node: item["code"])}:{limit}";
                }),
            ];
        }
    }
}
