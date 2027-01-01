using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Proofs of what the password routes of the real host do for an account that has only a link of Google. Each
/// test makes its account the way a person does, through the real routes: the start, the form of the page of
/// the stand-in, the callback and the sign-up with the acceptance. The forgot-password route sends the reset
/// e-mail and answers as for an address without an account, and the reset link sets a password, so the account
/// then has both ways in and every older session ends at its stamp check. A sign-in with a password is
/// answered exactly as a wrong password, and the wrong passwords lock only the password: a sign-in with Google
/// still opens the account. A sign-up with a password for the address changes nothing and sends "you already
/// have an account", and the route that sends the verification e-mail again sends nothing. Where two answers
/// are compared, the comparison covers the status, the body apart from the trace id and every header but the
/// date.
/// </summary>
public sealed class GoogleOnlyAccountTests
{
    /// <summary>
    /// The forgot-password route answers for an account that has only a link of Google exactly as for an
    /// address without an account: 204, no body and the same headers. The account gets one e-mail, the reset
    /// e-mail, whose link opens the reset page with the id of the account, and one mail stamp, of that kind.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostForgotPassword_GoogleOnlyAccount_SendsTheResetMailAndAnswersAsForAnUnknownAddress()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient browser = GoogleFlow.CreateClient(factory: host);
        using HttpClient visitor = host.CreateClient();
        Guid accountId = await SignUpWithGoogleAsync(host: host, browser: browser);

        Answer forTheAccount = await PostAddressAsync(
                client: visitor,
                route: ApiRoutes.AccountForgotPassword,
                email: Email);
        Answer forNobody = await PostAddressAsync(
                client: visitor,
                route: ApiRoutes.AccountForgotPassword,
                email: UnknownEmail);

        forNobody.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        forNobody.Text.ShouldBeEmpty();
        ShouldAnswerAlike(answer: forTheAccount, other: forNobody);
        CaughtMail.Message mail = await WaitForMailAsync(folder: host.MailFolder);
        mail.Subject.ShouldBe(expected: ResetSubject);
        MailLink.Target link = MailLink.Parse(body: mail.Body);
        link.Path.ShouldBe(expected: ResetPasswordPage);
        link.AccountId.ShouldBe(expected: accountId);
        AccountMailStamp stamp = (await ReadAsync<AccountMailStamp>(host: host)).ShouldHaveSingleItem();
        stamp.AccountId.ShouldBe(expected: accountId);
        stamp.Kind.ShouldBe(expected: MailKind.ResetPassword);
        CaughtMail.ReadAll(folder: host.MailFolder).ShouldHaveSingleItem();
    }

    /// <summary>
    /// The reset link sets a password for an account that has only a link of Google, because the link proves
    /// the mailbox. Afterwards the new password signs in, the route of the ways in answers that the account
    /// has a password and a link of Google, and a sign-in with Google still opens the same account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostResetPassword_GoogleOnlyAccount_SetsAPasswordThatSignsIn()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient browser = GoogleFlow.CreateClient(factory: host);
        using HttpClient visitor = host.CreateClient();
        using HttpClient laterBrowser = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignUpWithGoogleAsync(host: host, browser: browser);
        MailLink.Target link = await AskForAResetLinkAsync(host: host, client: visitor);

        Answer reset = await PostResetAsync(client: visitor, link: link);
        Answer signIn = await PostSignInAsync(client: visitor, email: Email, password: NewPassword);
        Answer waysIn = await SendAsync(
                client: visitor,
                method: HttpMethod.Get,
                route: ApiRoutes.AccountSignInMethods,
                body: null);
        using HttpResponseMessage callback = await GoogleFlow.SignInAsync(client: laterBrowser, email: Email);

        link.AccountId.ShouldBe(expected: accountId);
        reset.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        signIn.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        waysIn.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        waysIn.Body()[HasPasswordMember].ShouldNotBeNull().GetValue<bool>().ShouldBeTrue();
        waysIn.Body()[HasGoogleMember].ShouldNotBeNull().GetValue<bool>().ShouldBeTrue();
        GoogleFlow.LocationOf(response: callback).ShouldBe(expected: GoogleFlow.SignInPage);
        (await GoogleFlow.SignedInEmailAsync(client: laterBrowser)).ShouldBe(expected: Email);
        StoredAccount stored = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();
        stored.Id.ShouldBe(expected: accountId);
        stored.PasswordHash.ShouldNotBeNullOrWhiteSpace();
    }

    /// <summary>
    /// A sign-in with a password for an account that has only a link of Google is answered exactly as a wrong
    /// password for an account that has a password: 401 with the code <c>InvalidCredentials</c>, the same body
    /// apart from the trace id, the same headers and no cookie. So the answer does not tell that the account
    /// has no password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_GoogleOnlyAccount_AnswersExactlyAsAWrongPassword()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient browser = GoogleFlow.CreateClient(factory: host);
        using HttpClient visitor = host.CreateClient();
        _ = await SignUpWithGoogleAsync(host: host, browser: browser);
        _ = await TestAccounts.CreateVerifiedAsync(factory: host, client: visitor, email: PasswordEmail);

        Answer googleOnly = await PostSignInAsync(client: visitor, email: Email, password: WrongPassword);
        Answer wrongPassword = await PostSignInAsync(
                client: visitor,
                email: PasswordEmail,
                password: WrongPassword);

        wrongPassword.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        wrongPassword.Code().ShouldBe(expected: InvalidCredentials);
        ShouldAnswerAlike(answer: googleOnly, other: wrongPassword);
        googleOnly.SetCookies.ShouldBeEmpty();
        wrongPassword.SetCookies.ShouldBeEmpty();
    }

    /// <summary>
    /// The wrong passwords that lock an account lock only the password of an account that has only a link of
    /// Google. Each of the five tries answers 401, the stored end of the lock is later than the system clock,
    /// the account still has no password, and a sign-in with Google then opens the account all the same.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignIn_GoogleOnlyAccountManyTimes_LocksThePasswordWayOnly()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient browser = GoogleFlow.CreateClient(factory: host);
        using HttpClient visitor = host.CreateClient();
        using HttpClient laterBrowser = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignUpWithGoogleAsync(host: host, browser: browser);

        List<Answer> wrong = [];
        for (int attempt = 0; attempt < FailuresThatLock; attempt++)
        {
            wrong.Add(item: await PostSignInAsync(client: visitor, email: Email, password: WrongPassword));
        }

        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        StoredAccount stored = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();
        using HttpResponseMessage callback = await GoogleFlow.SignInAsync(client: laterBrowser, email: Email);

        wrong.ShouldAllBe(elementPredicate: answer => answer.StatusCode == HttpStatusCode.Unauthorized);
        wrong.ShouldAllBe(elementPredicate: answer => answer.SetCookies.Count == 0);
        stored.Id.ShouldBe(expected: accountId);
        stored.PasswordHash.ShouldBeNull();
        stored.LockoutEnd.ShouldNotBeNull().ShouldBeGreaterThan(expected: now);
        GoogleFlow.LocationOf(response: callback).ShouldBe(expected: GoogleFlow.SignInPage);
        (await GoogleFlow.SignedInEmailAsync(client: laterBrowser)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// A sign-up with a password for the address of an account that has only a link of Google answers 204
    /// exactly as a sign-up for a new address, and changes nothing: the account keeps its id, its security
    /// stamp and its link, it still has no password, and the browser of its owner stays signed in. The owner
    /// gets the e-mail "you already have an account", which names both ways in, in general words.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_AddressOfAGoogleOnlyAccount_Returns204AndChangesNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient browser = GoogleFlow.CreateClient(factory: host);
        using HttpClient visitor = host.CreateClient();
        Guid accountId = await SignUpWithGoogleAsync(host: host, browser: browser);
        StoredAccount before = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();
        IdentityUserLogin<Guid> linkBefore = (await ReadAsync<IdentityUserLogin<Guid>>(host: host))
                .ShouldHaveSingleItem();

        Answer answer = await PostSignUpAsync(client: visitor, email: Email);
        StoredAccount after = await ReadAccountAsync(host: host, accountId: accountId);
        Answer forANewAddress = await PostSignUpAsync(client: visitor, email: UnknownEmail);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        answer.Text.ShouldBeEmpty();
        ShouldAnswerAlike(answer: answer, other: forANewAddress);
        after.PasswordHash.ShouldBeNull();
        after.EmailConfirmed.ShouldBeTrue();
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        IdentityUserLogin<Guid> linkAfter = (await ReadAsync<IdentityUserLogin<Guid>>(host: host))
                .ShouldHaveSingleItem();
        linkAfter.UserId.ShouldBe(expected: accountId);
        linkAfter.LoginProvider.ShouldBe(expected: AccountLoginProviders.Google);
        linkAfter.ProviderKey.ShouldBe(expected: linkBefore.ProviderKey);
        (await GoogleFlow.SignedInEmailAsync(client: browser)).ShouldBe(expected: Email);
        CaughtMail.Message mail = await WaitForMailAsync(folder: host.MailFolder);
        mail.Subject.ShouldBe(expected: AccountExistsSubject);
        mail.Body.ShouldContain(expected: BothWaysInSentence, caseSensitivity: Case.Sensitive);
    }

    /// <summary>
    /// The route that sends the verification e-mail again answers for an account that has only a link of
    /// Google exactly as for an address without an account, 204 with no body and the same headers, and sends
    /// nothing: the address is verified from the start, so the host holds no mail stamp, no queued e-mail and
    /// no caught e-mail.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostResendVerification_GoogleOnlyAccount_AnswersAsForAnyAddressAndSendsNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient browser = GoogleFlow.CreateClient(factory: host);
        using HttpClient visitor = host.CreateClient();
        _ = await SignUpWithGoogleAsync(host: host, browser: browser);

        Answer forTheAccount = await PostAddressAsync(
                client: visitor,
                route: ApiRoutes.AccountResendVerification,
                email: Email);
        Answer forNobody = await PostAddressAsync(
                client: visitor,
                route: ApiRoutes.AccountResendVerification,
                email: UnknownEmail);

        forNobody.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        forNobody.Text.ShouldBeEmpty();
        ShouldAnswerAlike(answer: forTheAccount, other: forNobody);
        (await ReadAsync<AccountMailStamp>(host: host)).ShouldBeEmpty();
        (await ReadAsync<OutboxMessage>(host: host)).ShouldBeEmpty();
        CaughtMail.ReadAll(folder: host.MailFolder).ShouldBeEmpty();
    }

    /// <summary>
    /// A reset of the password ends the other sessions of an account that has only a link of Google. The
    /// browser that signed up with Google holds a session; another browser, with no session, sets a password
    /// with the reset link. One second before the stamp check interval has passed, the session of the first
    /// browser still reads as signed in, and at the interval it reads as signed out. The host runs on a test
    /// clock, so the test does not wait.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostResetPassword_GoogleOnlyAccount_EndsItsOtherSessions()
    {
        var clock = new TestClock(now: TimeProvider.System.GetUtcNow());
        await using var host = new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
        using HttpClient browser = GoogleFlow.CreateClient(factory: host);
        using HttpClient visitor = host.CreateClient();
        _ = await SignUpWithGoogleAsync(host: host, browser: browser);
        string? beforeTheReset = await GoogleFlow.SignedInEmailAsync(client: browser);
        MailLink.Target link = await AskForAResetLinkAsync(host: host, client: visitor);

        Answer reset = await PostResetAsync(client: visitor, link: link);
        clock.Advance(by: _stampCheckInterval - _oneSecond);
        string? withinTheInterval = await GoogleFlow.SignedInEmailAsync(client: browser);
        clock.Advance(by: _oneSecond);
        string? atTheInterval = await GoogleFlow.SignedInEmailAsync(client: browser);

        beforeTheReset.ShouldBe(expected: Email);
        reset.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        withinTheInterval.ShouldBe(expected: Email);
        atTheInterval.ShouldBeNull();
    }

    private const string Email = "ada.lovelace@example.test";
    private const string PasswordEmail = "grace.hopper@example.test";
    private const string UnknownEmail = "nobody@example.test";
    private const string NewPassword = "Another-Password-No-002";
    private const string WrongPassword = "Not-The-Password-No-004";
    private const string InvalidCredentials = "InvalidCredentials";
    private const string ResetPasswordPage = "/reset-password";
    private const string ResetSubject = "Set a new password";
    private const string AccountExistsSubject = "You already have an account";
    private const string BothWaysInSentence =
            "You can sign in with your password or with Google, whichever your account has.";

    private const string HasPasswordMember = "hasPassword";
    private const string HasGoogleMember = "hasGoogle";
    private const string TraceIdMember = "traceId";
    private const string DateHeader = "Date";
    private const string SetCookieHeader = "Set-Cookie";
    private const int FailuresThatLock = 5;
    private const int MailWaitSeconds = 30;

    private static readonly TimeSpan _stampCheckInterval = TimeSpan.FromMinutes(minutes: 5);
    private static readonly TimeSpan _oneSecond = TimeSpan.FromSeconds(seconds: 1);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    /// <summary>
    /// Two answers are one answer: the same status, the same body apart from the trace id, and the same
    /// headers, names and values, but for the date.
    /// </summary>
    private static void ShouldAnswerAlike(Answer answer, Answer other)
    {
        answer.StatusCode.ShouldBe(expected: other.StatusCode);
        answer.TextWithoutTheTraceId().ShouldBe(expected: other.TextWithoutTheTraceId());
        answer.Headers.ShouldBe(expected: other.Headers);
    }

    /// <summary>
    /// Makes an account that has only a link of Google, as a person does: the start, the form of the page of
    /// the stand-in, the callback, and the sign-up with the acceptance of the two documents. The browser is
    /// signed in afterwards.
    /// </summary>
    private static async Task<Guid> SignUpWithGoogleAsync(WebApplicationFactory<Program> host, HttpClient browser)
    {
        await GoogleFlow.ReachConsentPageAsync(client: browser, email: Email);
        using HttpResponseMessage accepted = await GoogleFlow.AcceptAsync(client: browser);

        accepted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        AccountDto? account = await GoogleFlow.FindAccountAsync(factory: host, email: Email);
        return account.ShouldNotBeNull().Id;
    }

    /// <summary>
    /// Asks for a reset link as a user does and reads it: it posts the address of the account to the
    /// forgot-password route and waits for the e-mail, which is the only one the account gets.
    /// </summary>
    private static async Task<MailLink.Target> AskForAResetLinkAsync(ResumeApiFactory host, HttpClient client)
    {
        Answer answer = await PostAddressAsync(
                client: client,
                route: ApiRoutes.AccountForgotPassword,
                email: Email);
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        CaughtMail.Message mail = await WaitForMailAsync(folder: host.MailFolder);
        mail.Subject.ShouldBe(expected: ResetSubject);
        MailLink.Target link = MailLink.Parse(body: mail.Body);
        link.Path.ShouldBe(expected: ResetPasswordPage);
        return link;
    }

    private static async Task<CaughtMail.Message> WaitForMailAsync(string folder)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(token: Token);
        bound.CancelAfter(delay: TimeSpan.FromSeconds(seconds: MailWaitSeconds));
        return await CaughtMail.WaitForAsync(folder: folder, recipient: Email, cancellationToken: bound.Token);
    }

    private static async Task<TEntity[]> ReadAsync<TEntity>(WebApplicationFactory<Program> host)
            where TEntity : class
    {
        IDbContextFactory<ResumeDbContext> contexts =
                host.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<TEntity>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }

    private static async Task<StoredAccount> ReadAccountAsync(WebApplicationFactory<Program> host, Guid accountId)
    {
        StoredAccount[] accounts = await ReadAsync<StoredAccount>(host: host);
        return accounts.Single(predicate: account => account.Id == accountId);
    }

    private static Task<Answer> PostAddressAsync(HttpClient client, string route, string email)
    {
        return SendAsync(
                client: client,
                method: HttpMethod.Post,
                route: route,
                body: new JsonObject { ["email"] = email });
    }

    private static Task<Answer> PostSignInAsync(HttpClient client, string email, string password)
    {
        return SendAsync(
                client: client,
                method: HttpMethod.Post,
                route: ApiRoutes.AccountSignIn,
                body: new JsonObject { ["email"] = email, ["password"] = password });
    }

    private static Task<Answer> PostSignUpAsync(HttpClient client, string email)
    {
        var body = new JsonObject
        {
            ["email"] = email,
            ["password"] = TestAccounts.Password,
            ["acceptsDocuments"] = true,
            ["termsVersion"] = TestAccounts.DocumentVersion,
            ["privacyVersion"] = TestAccounts.PrivacyVersion,
            ["language"] = TestAccounts.Language,
        };
        return SendAsync(client: client, method: HttpMethod.Post, route: ApiRoutes.AccountSignUp, body: body);
    }

    private static Task<Answer> PostResetAsync(HttpClient client, MailLink.Target link)
    {
        var body = new JsonObject
        {
            ["accountId"] = link.AccountIdText,
            ["token"] = link.Token,
            ["newPassword"] = NewPassword,
        };
        return SendAsync(
                client: client,
                method: HttpMethod.Post,
                route: ApiRoutes.AccountResetPassword,
                body: body);
    }

    private static async Task<Answer> SendAsync(HttpClient client, HttpMethod method, string route, JsonObject? body)
    {
        using var request = new HttpRequestMessage(method: method, requestUri: route);
        if (body is not null)
        {
            request.Content = JsonContent.Create(inputValue: body);
        }

        using HttpResponseMessage response = await client.SendAsync(request: request, cancellationToken: Token);
        string text = await response.Content.ReadAsStringAsync(cancellationToken: Token);
        IEnumerable<KeyValuePair<string, IEnumerable<string>>> headers = response.Headers
                .Concat(second: response.Content.Headers)
                .Where(predicate: header => !string.Equals(
                        a: header.Key,
                        b: DateHeader,
                        comparisonType: StringComparison.OrdinalIgnoreCase));
        return new Answer(
                statusCode: response.StatusCode,
                text: text,
                headers:
                [
                    .. headers
                            .Select(selector: header =>
                                    $"{header.Key}: {string.Join(separator: ", ", values: header.Value)}")
                            .Order(comparer: StringComparer.OrdinalIgnoreCase),
                ],
                setCookies: response.Headers.TryGetValues(name: SetCookieHeader, values: out IEnumerable<string>? set)
                        ? [.. set]
                        : []);
    }

    /// <summary>What a route answered: the status, the body, every header but the date, and the cookies.</summary>
    private sealed class Answer
    {
        internal Answer(
                HttpStatusCode statusCode,
                string text,
                IReadOnlyList<string> headers,
                IReadOnlyList<string> setCookies)
        {
            StatusCode = statusCode;
            Text = text;
            Headers = headers;
            SetCookies = setCookies;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string Text { get; }

        /// <summary>Gets every header of the answer but the date, each as its name and its values, in order.</summary>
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
            return Body()["code"]?.GetValue<string>();
        }

        /// <summary>
        /// Reads the body for a comparison with another answer: an empty body as it is, and a problem body
        /// without its trace id, which differs from request to request.
        /// </summary>
        internal string TextWithoutTheTraceId()
        {
            if (Text.Length == 0)
            {
                return Text;
            }

            JsonObject body = Body();
            body.Remove(propertyName: TraceIdMember).ShouldBeTrue();
            return body.ToJsonString();
        }
    }
}
