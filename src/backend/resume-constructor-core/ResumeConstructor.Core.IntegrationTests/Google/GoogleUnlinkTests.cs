using System;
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
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Proofs of the route that disconnects the Google account of the signed-in account, on the real host with the
/// Google stand-in. The account is the one of the session, and the request has no body. A Google link is
/// removed only from an account that has a password, because no change may leave an account without a way in;
/// this holds also when the password is removed at the same moment. A link that is removed gives the account a
/// new security stamp and the browser its session cookie again. Afterwards the Google account opens no account,
/// and it can be connected again, to this account or to another. The route sends no e-mail.
/// </summary>
public sealed class GoogleUnlinkTests
{
    /// <summary>
    /// An account that has a password and a Google link disconnects Google: the answer is 204 with no body,
    /// and the ways-in route then answers the password alone. A sign-in with that Google account, whose address
    /// is the address of the account, no longer opens the account: it ends on the sign-in page with the result
    /// <c>account-exists</c> and signs nobody in. The password still signs in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostUnlink_AccountWithBothWays_Returns204AndGoogleNoLongerOpensTheAccount()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithBothWaysAsync(host: host, client: client);

        using HttpResponseMessage answer = await UnlinkAsync(client: client);
        JsonNode waysIn = await WaysInAsync(client: client);
        using HttpResponseMessage signIn = await GoogleFlow.SignInAsync(
                client: otherBrowser,
                email: Email,
                subject: Subject);
        string? afterGoogle = await GoogleFlow.SignedInEmailAsync(client: otherBrowser);
        await TestAccounts.SignInAsync(client: otherBrowser, email: Email);

        await ShouldBeEmptyAsync(answer: answer);
        waysIn[HasPasswordMember].ShouldNotBeNull().GetValue<bool>().ShouldBeTrue();
        waysIn[HasGoogleMember].ShouldNotBeNull().GetValue<bool>().ShouldBeFalse();
        (await HasGoogleLinkAsync(host: host, accountId: accountId)).ShouldBeFalse();
        (await LinkedAccountOfAsync(host: host, subject: Subject)).ShouldBeNull();
        GoogleFlow.LocationOf(response: signIn).ShouldBe(expected: SignInPageWithAccountExists);
        afterGoogle.ShouldBeNull();
        (await GoogleFlow.SignedInEmailAsync(client: otherBrowser)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// The Google link of an account that has no password is its last way in and is not removed: the answer is
    /// 409 as a problem body with the code <c>LastSignInMethod</c>, it sets no cookie, the account keeps its
    /// link and its security stamp, and a sign-in with the Google account still opens it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostUnlink_GoogleIsTheLastWayIn_Returns409LastSignInMethodAndChangesNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithGoogleAloneAsync(host: host, client: client);
        string stampBefore = await ReadStampAsync(host: host, accountId: accountId);

        using HttpResponseMessage answer = await UnlinkAsync(client: client);
        using HttpResponseMessage signIn = await GoogleFlow.SignInAsync(
                client: otherBrowser,
                email: Email,
                subject: Subject);

        await ShouldBeProblemAsync(answer: answer, statusCode: HttpStatusCode.Conflict, code: "LastSignInMethod");
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await LinkedAccountOfAsync(host: host, subject: Subject)).ShouldBe(expected: accountId);
        (await ReadStampAsync(host: host, accountId: accountId)).ShouldBe(expected: stampBefore);
        GoogleFlow.LocationOf(response: signIn).ShouldBe(expected: GoogleFlow.SignInPage);
        (await GoogleFlow.SignedInEmailAsync(client: otherBrowser)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// Disconnecting Google from an account that has no Google link changes nothing, and the state that was
    /// asked for holds already: the answer is 204 with no body and sets no cookie, the account keeps its
    /// security stamp, and another browser of the account is still signed in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostUnlink_AccountWithoutGoogle_Returns204AndChangesNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: host, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);
        await TestAccounts.SignInAsync(client: otherBrowser, email: Email);
        string stampBefore = await ReadStampAsync(host: host, accountId: accountId);

        using HttpResponseMessage answer = await UnlinkAsync(client: client);
        JsonNode waysIn = await WaysInAsync(client: client);

        await ShouldBeEmptyAsync(answer: answer);
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await ReadStampAsync(host: host, accountId: accountId)).ShouldBe(expected: stampBefore);
        waysIn[HasPasswordMember].ShouldNotBeNull().GetValue<bool>().ShouldBeTrue();
        waysIn[HasGoogleMember].ShouldNotBeNull().GetValue<bool>().ShouldBeFalse();
        (await GoogleFlow.SignedInEmailAsync(client: otherBrowser)).ShouldBe(expected: Email);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// A call without a session gets 401 as a problem body with the code <c>NotSignedIn</c> and sets no cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostUnlink_WithoutASession_Returns401NotSignedIn()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        using HttpResponseMessage answer = await UnlinkAsync(client: client);

        await ShouldBeProblemAsync(answer: answer, statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
    }

    /// <summary>
    /// The session of an account whose row was removed is ended: the call gets 401 as a problem body with the
    /// code <c>NotSignedIn</c>, and the answer deletes the session cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostUnlink_AccountGone_Returns401AndDeletesTheSessionCookie()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await SignInWithBothWaysAsync(host: host, client: client);
        await RemoveEveryAccountAsync(host: host);

        using HttpResponseMessage answer = await UnlinkAsync(client: client);

        await ShouldBeProblemAsync(answer: answer, statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
        string cookie = GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldNotBeNull();
        GoogleFlow.CookieValueOf(setCookie: cookie).ShouldBeEmpty();
    }

    /// <summary>
    /// The request header check comes before the session is looked at: a call without the header and without a
    /// session gets 400 with the code <c>RequestHeaderMissing</c>, not 401. The same call with the header gets
    /// 401, so the 400 is the answer of the header check.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostUnlink_WithoutTheRequestHeader_Returns400RequestHeaderMissing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient withTheHeader = GoogleFlow.CreateClient(factory: host);
        using HttpClient withoutTheHeader = GoogleFlow.CreateClient(factory: host);
        withoutTheHeader.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();

        using HttpResponseMessage refused = await UnlinkAsync(client: withoutTheHeader);
        using HttpResponseMessage notSignedIn = await UnlinkAsync(client: withTheHeader);

        await ShouldBeProblemAsync(
                answer: refused,
                statusCode: HttpStatusCode.BadRequest,
                code: "RequestHeaderMissing");
        await ShouldBeProblemAsync(answer: notSignedIn, statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
    }

    /// <summary>
    /// A link that is removed gives the account a new security stamp, and the answer gives the browser that
    /// disconnected its session cookie again. Another browser of the account still reads as signed in one
    /// second before the interval of the stamp check has passed, and as signed out at the interval; the browser
    /// that disconnected reads as signed in. The host runs on a test clock, so the test does not wait.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostUnlink_Done_IssuesTheCookieAgainAndEndsEveryOtherSession()
    {
        var clock = new TestClock(now: TimeProvider.System.GetUtcNow());
        await using var host = new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithBothWaysAsync(host: host, client: client);
        await TestAccounts.SignInAsync(client: otherBrowser, email: Email);
        string stampBefore = await ReadStampAsync(host: host, accountId: accountId);

        using HttpResponseMessage answer = await UnlinkAsync(client: client);
        clock.Advance(by: _interval - _oneSecond);
        string? otherWithinTheInterval = await GoogleFlow.SignedInEmailAsync(client: otherBrowser);
        clock.Advance(by: _oneSecond);
        string? otherAtTheInterval = await GoogleFlow.SignedInEmailAsync(client: otherBrowser);
        string? thisBrowser = await GoogleFlow.SignedInEmailAsync(client: client);

        await ShouldBeEmptyAsync(answer: answer);
        GoogleFlow.Sets(response: answer, name: GoogleFlow.SessionCookie).ShouldBeTrue();
        string stampAfter = await ReadStampAsync(host: host, accountId: accountId);
        string.Equals(a: stampAfter, b: stampBefore, comparisonType: StringComparison.Ordinal).ShouldBeFalse();
        otherWithinTheInterval.ShouldBe(expected: Email);
        otherAtTheInterval.ShouldBeNull();
        thisBrowser.ShouldBe(expected: Email);
    }

    /// <summary>
    /// An account that disconnected Google can connect another Google account. The browser that made the
    /// changes stays signed in through both, because each answer gave it the session cookie again. Afterwards
    /// the account is linked to the second Google account and not to the first.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostUnlink_ThenConnectAnotherGoogleAccount_Works()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithBothWaysAsync(host: host, client: client);

        using HttpResponseMessage unlinked = await UnlinkAsync(client: client);
        using HttpResponseMessage connected = await GoogleFlow.ConnectAsync(
                client: client,
                email: GoogleEmail,
                subject: OtherSubject);
        JsonNode waysIn = await WaysInAsync(client: client);

        await ShouldBeEmptyAsync(answer: unlinked);
        GoogleFlow.LocationOf(response: connected).ShouldBe(expected: AccountPageWithConnected);
        waysIn[HasGoogleMember].ShouldNotBeNull().GetValue<bool>().ShouldBeTrue();
        (await LinkedAccountOfAsync(host: host, subject: OtherSubject)).ShouldBe(expected: accountId);
        (await LinkedAccountOfAsync(host: host, subject: Subject)).ShouldBeNull();
    }

    /// <summary>
    /// A Google account that one account disconnected is free again: another account connects it, and a
    /// sign-in with it then opens that other account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostUnlink_ThenTheGoogleAccountConnectsToAnotherAccount_Works()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        using HttpClient thirdBrowser = GoogleFlow.CreateClient(factory: host);
        _ = await SignInWithBothWaysAsync(host: host, client: client);
        Guid otherId = await TestAccounts.CreateVerifiedAsync(factory: host, client: otherBrowser, email: OtherEmail);
        await TestAccounts.SignInAsync(client: otherBrowser, email: OtherEmail);

        using HttpResponseMessage unlinked = await UnlinkAsync(client: client);
        using HttpResponseMessage connected = await GoogleFlow.ConnectAsync(
                client: otherBrowser,
                email: GoogleEmail,
                subject: Subject);
        using HttpResponseMessage signIn = await GoogleFlow.SignInAsync(
                client: thirdBrowser,
                email: GoogleEmail,
                subject: Subject);

        await ShouldBeEmptyAsync(answer: unlinked);
        GoogleFlow.LocationOf(response: connected).ShouldBe(expected: AccountPageWithConnected);
        (await LinkedAccountOfAsync(host: host, subject: Subject)).ShouldBe(expected: otherId);
        GoogleFlow.LocationOf(response: signIn).ShouldBe(expected: GoogleFlow.SignInPage);
        (await GoogleFlow.SignedInEmailAsync(client: thirdBrowser)).ShouldBe(expected: OtherEmail);
    }

    /// <summary>
    /// No two changes leave an account without a way in. An account that has a password and a Google link sends
    /// the removal of the password and the disconnect of Google at the same time, many times over, and each
    /// time the account gets both ways back first. Every time one request is answered 204 and the other 409
    /// with the code <c>LastSignInMethod</c>, and the ways-in route then answers exactly one way.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RemovePasswordAndUnlink_AtTheSameTime_LeaveOneWayIn()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithBothWaysAsync(host: host, client: client);

        for (int round = 0; round < Rounds; round++)
        {
            await GiveBothWaysAsync(host: host, accountId: accountId);
            await TestAccounts.SignInAsync(client: client, email: Email);

            string[] answers = await SendBothAtOnceAsync(client: client, unlinkFirst: round % 2 == 0);
            JsonNode waysIn = await WaysInAsync(client: client);

            answers.ShouldBe(expected: [Done, RefusedAsTheLastWayIn], ignoreOrder: true);
            bool hasPassword = waysIn[HasPasswordMember].ShouldNotBeNull().GetValue<bool>();
            bool hasGoogle = waysIn[HasGoogleMember].ShouldNotBeNull().GetValue<bool>();
            (hasPassword ^ hasGoogle).ShouldBeTrue();
        }
    }

    /// <summary>
    /// A disconnect sends no notice. The account of the test was made without an e-mail, through the ports of
    /// the host; after its disconnect the host stores no mail stamp and no row of the e-mail queue, and its
    /// mail folder holds no e-mail.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostUnlink_Done_QueuesNoMail()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithGoogleAloneAsync(host: host, client: client);
        await GiveBothWaysAsync(host: host, accountId: accountId);
        await TestAccounts.SignInAsync(client: client, email: Email);

        using HttpResponseMessage answer = await UnlinkAsync(client: client);

        await ShouldBeEmptyAsync(answer: answer);
        (await HasGoogleLinkAsync(host: host, accountId: accountId)).ShouldBeFalse();
        (await ReadAsync<AccountMailStamp>(host: host)).ShouldBeEmpty();
        (await ReadAsync<OutboxMessage>(host: host)).ShouldBeEmpty();
        CaughtMail.ReadAll(folder: host.MailFolder).ShouldBeEmpty();
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";
    private const string GoogleEmail = "ada.at.google@example.test";
    private const string Subject = "google-subject-of-ada-000000000001";
    private const string OtherSubject = "google-subject-of-ada-000000000002";
    private const string HasPasswordMember = "hasPassword";
    private const string HasGoogleMember = "hasGoogle";
    private const string CodeMember = "code";
    private const string ProblemMediaType = "application/problem+json";
    private const string Done = "204:";
    private const string RefusedAsTheLastWayIn = "409:LastSignInMethod";
    private const int Rounds = 24;
    private const string AccountPageWithConnected =
            GoogleFlow.AccountPage + "?" + GoogleResultCodes.QueryName + "=" + GoogleResultCodes.Connected;
    private const string SignInPageWithAccountExists =
            GoogleFlow.SignInPage + "?" + GoogleResultCodes.QueryName + "=" + GoogleResultCodes.AccountExists;

    private static readonly TimeSpan _interval = TimeSpan.FromMinutes(minutes: 5);
    private static readonly TimeSpan _oneSecond = TimeSpan.FromSeconds(seconds: 1);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static async Task ShouldBeEmptyAsync(HttpResponseMessage answer)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        (await answer.Content.ReadAsByteArrayAsync(cancellationToken: Token)).ShouldBeEmpty();
        answer.Headers.Location.ShouldBeNull();
    }

    private static async Task ShouldBeProblemAsync(HttpResponseMessage answer, HttpStatusCode statusCode, string code)
    {
        answer.StatusCode.ShouldBe(expected: statusCode);
        answer.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe(expected: ProblemMediaType);
        JsonNode body = (await answer.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: Token)).ShouldNotBeNull();
        body[CodeMember].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: code);
        answer.Headers.Location.ShouldBeNull();
    }

    private static async Task<HttpResponseMessage> UnlinkAsync(HttpClient client)
    {
        return await client.PostAsync(
                requestUri: ApiRoutes.AccountGoogleUnlink,
                content: null,
                cancellationToken: Token);
    }

    private static async Task<string> OutcomeOfAsync(HttpClient client, string route)
    {
        using HttpResponseMessage answer = await client.PostAsync(
                requestUri: route,
                content: null,
                cancellationToken: Token);
        if (answer.StatusCode == HttpStatusCode.NoContent)
        {
            return Done;
        }

        JsonNode? body = await answer.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: Token);
        return $"{(int)answer.StatusCode}:{body?[CodeMember]?.GetValue<string>()}";
    }

    private static async Task<string[]> SendBothAtOnceAsync(HttpClient client, bool unlinkFirst)
    {
        string first = unlinkFirst ? ApiRoutes.AccountGoogleUnlink : ApiRoutes.AccountRemovePassword;
        string second = unlinkFirst ? ApiRoutes.AccountRemovePassword : ApiRoutes.AccountGoogleUnlink;
        Task<string>[] sent =
        [
            Task.Run(function: () => OutcomeOfAsync(client: client, route: first), cancellationToken: Token),
            Task.Run(function: () => OutcomeOfAsync(client: client, route: second), cancellationToken: Token),
        ];
        return await Task.WhenAll(tasks: sent);
    }

    private static async Task<Guid> SignInWithBothWaysAsync(WebApplicationFactory<Program> host, HttpClient client)
    {
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: host, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);
        using HttpResponseMessage connected = await GoogleFlow.ConnectAsync(
                client: client,
                email: Email,
                subject: Subject);
        GoogleFlow.LocationOf(response: connected).ShouldBe(expected: AccountPageWithConnected);
        return accountId;
    }

    private static async Task<Guid> SignInWithGoogleAloneAsync(WebApplicationFactory<Program> host, HttpClient client)
    {
        Guid accountId = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        using HttpResponseMessage signedIn = await GoogleFlow.SignInAsync(
                client: client,
                email: Email,
                subject: Subject);
        GoogleFlow.Sets(response: signedIn, name: GoogleFlow.SessionCookie).ShouldBeTrue();
        return accountId;
    }

    private static async Task<JsonNode> WaysInAsync(HttpClient client)
    {
        using HttpResponseMessage response = await client.GetAsync(
                requestUri: ApiRoutes.AccountSignInMethods,
                cancellationToken: Token);
        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: Token)).ShouldNotBeNull();
    }

    /// <summary>
    /// Gives the account the way in it lacks, through the login port. The change renews the security stamp, so
    /// a browser that was signed in before signs in again before it changes a way in.
    /// </summary>
    private static async Task GiveBothWaysAsync(WebApplicationFactory<Program> host, Guid accountId)
    {
        await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
        IAccountLoginStore logins = scope.ServiceProvider.GetRequiredService<IAccountLoginStore>();
        SignInMethodsDto methods = (await logins.GetSignInMethodsAsync(
                accountId: accountId,
                provider: AccountLoginProviders.Google,
                cancellationToken: Token)).ShouldNotBeNull();
        if (!methods.HasPassword)
        {
            LoginChangeResultDto added = await logins.AddPasswordAsync(
                    accountId: accountId,
                    password: TestAccounts.Password,
                    securityStamp: await TestAccounts.SecurityStampOfAsync(factory: host, accountId: accountId),
                    cancellationToken: Token);
            added.Outcome.ShouldBe(expected: LoginChangeOutcome.Done);
        }

        if (!methods.HasLogin)
        {
            LoginChangeResultDto linked = await logins.AddLoginAsync(
                    accountId: accountId,
                    provider: AccountLoginProviders.Google,
                    providerKey: Subject,
                    securityStamp: await TestAccounts.SecurityStampOfAsync(factory: host, accountId: accountId),
                    cancellationToken: Token);
            linked.Outcome.ShouldBe(expected: LoginChangeOutcome.Done);
        }
    }

    private static async Task<bool> HasGoogleLinkAsync(WebApplicationFactory<Program> host, Guid accountId)
    {
        await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
        IAccountLoginStore logins = scope.ServiceProvider.GetRequiredService<IAccountLoginStore>();
        SignInMethodsDto? methods = await logins.GetSignInMethodsAsync(
                accountId: accountId,
                provider: AccountLoginProviders.Google,
                cancellationToken: Token);
        return methods.ShouldNotBeNull().HasLogin;
    }

    private static async Task<Guid?> LinkedAccountOfAsync(WebApplicationFactory<Program> host, string subject)
    {
        await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
        IAccountLoginStore logins = scope.ServiceProvider.GetRequiredService<IAccountLoginStore>();
        AccountDto? account = await logins.FindByLoginAsync(
                provider: AccountLoginProviders.Google,
                providerKey: subject,
                cancellationToken: Token);
        return account?.Id;
    }

    private static async Task<string> ReadStampAsync(WebApplicationFactory<Program> host, Guid accountId)
    {
        StoredAccount[] accounts = await ReadAsync<StoredAccount>(host: host);
        return accounts.Single(predicate: account => account.Id == accountId).SecurityStamp.ShouldNotBeNull();
    }

    private static async Task<TEntity[]> ReadAsync<TEntity>(WebApplicationFactory<Program> host)
            where TEntity : class
    {
        IDbContextFactory<ResumeDbContext> contexts =
                host.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<TEntity>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }

    private static async Task RemoveEveryAccountAsync(WebApplicationFactory<Program> host)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                host.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        int removed = await context.Set<StoredAccount>().ExecuteDeleteAsync(cancellationToken: Token);
        removed.ShouldBe(expected: 1);
    }
}
