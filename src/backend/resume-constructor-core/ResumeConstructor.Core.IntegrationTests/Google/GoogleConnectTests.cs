using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.API.Account;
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
/// Proofs of a connect, on the real host with the Google stand-in: a signed-in user links a Google account to
/// the account of the session through the same trip as a sign-in. The start route with the purpose of a connect
/// needs a session and refuses an account that has a Google link. The callback links only when the session of
/// the browser at the callback is the account the flow cookie names, which is checked before the provider is
/// called; the link is stored by the subject of the Google account, and no e-mail address is compared. A connect
/// always ends on the account page of the app under the public address, with one result. A connect that is made
/// gives the account a new security stamp and the browser its session cookie again. It makes no account, starts
/// no sign-up, sends no e-mail and writes no value of the trip to a log.
/// </summary>
public sealed class GoogleConnectTests
{
    /// <summary>
    /// A start with the purpose of a connect from a browser without a session is answered 401 as a problem body
    /// with the code <c>NotSignedIn</c>, and the answer sets no flow cookie, so no trip to Google begins.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostStart_ConnectWithoutASession_Returns401NotSignedInAndSetsNoFlowCookie()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        using HttpResponseMessage answer = await PostStartAsync(client: client, body: GoogleFlow.ConnectBody());

        await ShouldBeProblemAsync(answer: answer, statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.FlowCookie).ShouldBeNull();
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
    }

    /// <summary>
    /// An account that has a Google link cannot start a second connect: the answer is 409 as a problem body
    /// with the code <c>GoogleAlreadyConnected</c>, and it sets no flow cookie. The browser stays signed in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostStart_ConnectWhenGoogleIsConnected_Returns409GoogleAlreadyConnected()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        using HttpResponseMessage signedIn = await GoogleFlow.SignInAsync(
                client: client,
                email: Email,
                subject: Subject);

        using HttpResponseMessage answer = await PostStartAsync(client: client, body: GoogleFlow.ConnectBody());

        GoogleFlow.Sets(response: signedIn, name: GoogleFlow.SessionCookie).ShouldBeTrue();
        await ShouldBeProblemAsync(answer: answer, statusCode: HttpStatusCode.Conflict, code: "GoogleAlreadyConnected");
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.FlowCookie).ShouldBeNull();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// The session of an account whose row was removed is ended: a start of a connect is answered 401 as a
    /// problem body with the code <c>NotSignedIn</c>, the answer deletes the session cookie, and it sets no
    /// flow cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostStart_ConnectAccountGone_Returns401AndDeletesTheSessionCookie()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await SignInWithAPasswordAsync(host: host, client: client);
        await RemoveEveryAccountAsync(host: host);

        using HttpResponseMessage answer = await PostStartAsync(client: client, body: GoogleFlow.ConnectBody());

        await ShouldBeProblemAsync(answer: answer, statusCode: HttpStatusCode.Unauthorized, code: "NotSignedIn");
        string cookie = GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldNotBeNull();
        GoogleFlow.CookieValueOf(setCookie: cookie).ShouldBeEmpty();
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.FlowCookie).ShouldBeNull();
    }

    /// <summary>
    /// A connect keeps no return path. A start of a connect with a return path in its body sets a flow cookie
    /// that holds the purpose of a connect, the id of the account of the session and no return path, and the
    /// callback of that flow sends the browser to the account page with the result alone.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostStart_Connect_IgnoresTheReturnPath()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithAPasswordAsync(host: host, client: client);

        Begun begun = await BeginAsync(client: client, body: GoogleFlow.ConnectBody(returnTo: ReturnPath));
        using HttpResponseMessage answer = await GoogleFlow.CallbackAsync(client: client, address: begun.Callback);

        GoogleFlowState flow = FlowOf(host: host, begun: begun);
        flow.Purpose.ToString().ShouldBe(expected: GoogleFlow.ConnectPurpose);
        flow.AccountId.ShouldBe(expected: accountId);
        flow.ReturnTo.ShouldBeNull();
        string location = GoogleFlow.LocationOf(response: answer);
        location.ShouldBe(expected: AccountPageWith(code: GoogleResultCodes.Connected));
        GoogleFlow.QueryOf(address: location).Keys.ShouldBe(expected: [GoogleResultCodes.QueryName]);
    }

    /// <summary>
    /// A signed-in account that has a password connects a Google account whose address equals its own. The
    /// callback sends the browser to the account page with the result <c>connected</c>, and the ways-in route
    /// then answers both ways. After a sign-out, a sign-in with that Google account opens this account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_Connect_LinksTheGoogleAccountAndRedirectsToTheAccountPageWithConnected()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        _ = await SignInWithAPasswordAsync(host: host, client: client);

        using HttpResponseMessage answer = await GoogleFlow.ConnectAsync(
                client: client,
                email: Email,
                subject: Subject);
        JsonNode waysIn = await WaysInAsync(client: client);
        await SignOutAsync(client: client);
        string? afterTheSignOut = await GoogleFlow.SignedInEmailAsync(client: client);
        using HttpResponseMessage signIn = await GoogleFlow.SignInAsync(client: client, email: Email, subject: Subject);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: AccountPageWith(code: GoogleResultCodes.Connected));
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.FlowCookie).ShouldBeTrue();
        waysIn[HasPasswordMember].ShouldNotBeNull().GetValue<bool>().ShouldBeTrue();
        waysIn[HasGoogleMember].ShouldNotBeNull().GetValue<bool>().ShouldBeTrue();
        afterTheSignOut.ShouldBeNull();
        GoogleFlow.LocationOf(response: signIn).ShouldBe(expected: GoogleFlow.SignInPage);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// The address of the Google account does not have to be the address of the account. A connect with a
    /// Google account of another address links it: the account keeps its own address, no account exists for
    /// the address of the Google account, and a sign-in with that Google account in another browser opens the
    /// account that connected it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ConnectGoogleAccountWithAnotherAddress_LinksAndTheAccountKeepsItsAddress()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithAPasswordAsync(host: host, client: client);

        using HttpResponseMessage answer = await GoogleFlow.ConnectAsync(
                client: client,
                email: GoogleEmail,
                subject: Subject);
        using HttpResponseMessage signIn = await GoogleFlow.SignInAsync(
                client: otherBrowser,
                email: GoogleEmail,
                subject: Subject);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: AccountPageWith(code: GoogleResultCodes.Connected));
        (await HasGoogleLinkAsync(host: host, accountId: accountId)).ShouldBeTrue();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
        AccountDto account = (await GoogleFlow.FindAccountAsync(factory: host, email: Email)).ShouldNotBeNull();
        account.Id.ShouldBe(expected: accountId);
        (await GoogleFlow.FindAccountAsync(factory: host, email: GoogleEmail)).ShouldBeNull();
        GoogleFlow.LocationOf(response: signIn).ShouldBe(expected: GoogleFlow.SignInPage);
        (await GoogleFlow.SignedInEmailAsync(client: otherBrowser)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// A connect does not ask whether Google calls the address verified: the address is not used, and the user
    /// proves the account by the session. A Google account whose address Google does not call verified is
    /// linked all the same.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ConnectGoogleDoesNotVerifyTheAddress_StillLinks()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithAPasswordAsync(host: host, client: client);

        using HttpResponseMessage answer = await GoogleFlow.ConnectAsync(
                client: client,
                email: GoogleEmail,
                verified: false,
                subject: Subject);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: AccountPageWith(code: GoogleResultCodes.Connected));
        (await HasGoogleLinkAsync(host: host, accountId: accountId)).ShouldBeTrue();
    }

    /// <summary>
    /// One Google account is linked to at most one account. A connect with a Google account that another
    /// account is linked to ends on the account page with the result <c>google-in-use</c> and links nothing:
    /// this account has no link, keeps its security stamp and gets no session cookie, and a sign-in with that
    /// Google account still opens the other account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ConnectGoogleAccountOfAnotherAccount_RedirectsWithGoogleInUseAndLinksNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithAPasswordAsync(host: host, client: client);
        _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: OtherEmail, subject: Subject);
        string stampBefore = await ReadStampAsync(host: host, accountId: accountId);

        using HttpResponseMessage answer = await GoogleFlow.ConnectAsync(
                client: client,
                email: GoogleEmail,
                subject: Subject);
        using HttpResponseMessage signIn = await GoogleFlow.SignInAsync(
                client: otherBrowser,
                email: GoogleEmail,
                subject: Subject);

        string location = GoogleFlow.LocationOf(response: answer);
        location.ShouldBe(expected: AccountPageWith(code: GoogleResultCodes.GoogleInUse));
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await HasGoogleLinkAsync(host: host, accountId: accountId)).ShouldBeFalse();
        (await ReadStampAsync(host: host, accountId: accountId)).ShouldBe(expected: stampBefore);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
        GoogleFlow.LocationOf(response: signIn).ShouldBe(expected: GoogleFlow.SignInPage);
        (await GoogleFlow.SignedInEmailAsync(client: otherBrowser)).ShouldBe(expected: OtherEmail);
    }

    /// <summary>
    /// The person cancelled at Google: the browser returns to the account page with the result
    /// <c>cancelled</c>. Nothing is linked, and the browser stays signed in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ConnectCancelled_RedirectsToTheAccountPageWithCancelled()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithAPasswordAsync(host: host, client: client);
        Begun begun = await BeginAsync(client: client, body: GoogleFlow.ConnectBody(), cancel: true);

        using HttpResponseMessage answer = await GoogleFlow.CallbackAsync(client: client, address: begun.Callback);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: AccountPageWith(code: GoogleResultCodes.Cancelled));
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.FlowCookie).ShouldBeTrue();
        (await HasGoogleLinkAsync(host: host, accountId: accountId)).ShouldBeFalse();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// A code the provider does not redeem ends the connect on the account page with the result
    /// <c>failed</c>, with the right flow cookie, the right state and the right session. Nothing is linked.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ConnectCodeTheProviderRefuses_RedirectsWithFailed()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithAPasswordAsync(host: host, client: client);
        Begun begun = await BeginAsync(client: client, body: GoogleFlow.ConnectBody());

        using HttpResponseMessage answer = await client.GetAsync(
                requestUri: CallbackPath(code: Changed(value: begun.Code), state: begun.State),
                cancellationToken: Token);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: AccountPageWith(code: GoogleResultCodes.Failed));
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await HasGoogleLinkAsync(host: host, accountId: accountId)).ShouldBeFalse();
    }

    /// <summary>
    /// A callback whose state is not the one of the flow cookie links nothing, whoever is signed in: the
    /// connect ends on the account page with the result <c>failed</c>, the code is not redeemed, so the
    /// provider still accepts it, and the flow cookie is deleted, so the good callback fails afterwards too.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ConnectAnotherState_RedirectsWithFailed()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithAPasswordAsync(host: host, client: client);
        Begun begun = await BeginAsync(client: client, body: GoogleFlow.ConnectBody());

        using HttpResponseMessage answer = await client.GetAsync(
                requestUri: CallbackPath(code: begun.Code, state: Changed(value: begun.State)),
                cancellationToken: Token);
        using HttpResponseMessage again = await GoogleFlow.CallbackAsync(client: client, address: begun.Callback);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: AccountPageWith(code: GoogleResultCodes.Failed));
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.FlowCookie).ShouldBeTrue();
        GoogleFlow.LocationOf(response: again).ShouldBe(expected: SignInPageWithFailed);
        (await HasGoogleLinkAsync(host: host, accountId: accountId)).ShouldBeFalse();
        await ShouldStillRedeemAsync(host: host, client: client, begun: begun);
    }

    /// <summary>
    /// A user who signs out between the start and the callback connects nothing: the callback finds no
    /// session, ends on the account page with the result <c>failed</c>, links nothing and signs nobody in. The
    /// provider was not called: it still accepts the code afterwards.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ConnectAfterASignOut_RedirectsWithFailedAndLinksNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithAPasswordAsync(host: host, client: client);
        Begun begun = await BeginAsync(client: client, body: GoogleFlow.ConnectBody());
        await SignOutAsync(client: client);

        using HttpResponseMessage answer = await GoogleFlow.CallbackAsync(client: client, address: begun.Callback);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: AccountPageWith(code: GoogleResultCodes.Failed));
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
        (await HasGoogleLinkAsync(host: host, accountId: accountId)).ShouldBeFalse();
        await ShouldStillRedeemAsync(host: host, client: client, begun: begun);
    }

    /// <summary>
    /// A connect never links to another account than the one that started it. A user starts a connect, and at
    /// the callback the browser holds the session of another account: the callback ends on the account page
    /// with the result <c>failed</c>, neither account has a link, the session is left as it is, and the
    /// provider was not called, so it still accepts the code afterwards.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ConnectWithTheSessionOfAnotherAccount_RedirectsWithFailedAndLinksNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithAPasswordAsync(host: host, client: client);
        Begun begun = await BeginAsync(client: client, body: GoogleFlow.ConnectBody());
        await SignOutAsync(client: client);
        Guid otherAccountId = await SignInWithAPasswordAsync(host: host, client: client, email: OtherEmail);

        using HttpResponseMessage answer = await GoogleFlow.CallbackAsync(client: client, address: begun.Callback);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: AccountPageWith(code: GoogleResultCodes.Failed));
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await HasGoogleLinkAsync(host: host, accountId: accountId)).ShouldBeFalse();
        (await HasGoogleLinkAsync(host: host, accountId: otherAccountId)).ShouldBeFalse();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: OtherEmail);
        await ShouldStillRedeemAsync(host: host, client: client, begun: begun);
    }

    /// <summary>
    /// The account got a link to the same Google account between the start and the callback, as from a second
    /// tab: the connect ends with the result <c>connected</c> and changes nothing. The account keeps the
    /// security stamp it has, and the answer sets no session cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ConnectSameGoogleAccountLinkedMeanwhile_RedirectsWithConnectedAndChangesNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithAPasswordAsync(host: host, client: client);
        Begun begun = await BeginAsync(client: client, body: GoogleFlow.ConnectBody());
        await LinkThroughThePortAsync(host: host, accountId: accountId, subject: Subject);
        string stampBefore = await ReadStampAsync(host: host, accountId: accountId);

        using HttpResponseMessage answer = await GoogleFlow.CallbackAsync(client: client, address: begun.Callback);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: AccountPageWith(code: GoogleResultCodes.Connected));
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await ReadStampAsync(host: host, accountId: accountId)).ShouldBe(expected: stampBefore);
        (await LinkedAccountOfAsync(host: host, subject: Subject)).ShouldBe(expected: accountId);
    }

    /// <summary>
    /// The account got a link to another Google account between the start and the callback: an account has at
    /// most one Google link, so the connect ends with the result <c>failed</c>, and the link the account has
    /// stays the only one.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ConnectAnotherGoogleAccountLinkedMeanwhile_RedirectsWithFailedAndKeepsTheLink()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithAPasswordAsync(host: host, client: client);
        Begun begun = await BeginAsync(client: client, body: GoogleFlow.ConnectBody());
        await LinkThroughThePortAsync(host: host, accountId: accountId, subject: OtherSubject);

        using HttpResponseMessage answer = await GoogleFlow.CallbackAsync(client: client, address: begun.Callback);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: AccountPageWith(code: GoogleResultCodes.Failed));
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await LinkedAccountOfAsync(host: host, subject: OtherSubject)).ShouldBe(expected: accountId);
        (await LinkedAccountOfAsync(host: host, subject: Subject)).ShouldBeNull();
    }

    /// <summary>
    /// A connect that is made gives the account a new security stamp, and the answer of the callback gives the
    /// browser that connected its session cookie again. Another browser of the account still reads as signed
    /// in one second before the interval of the stamp check has passed, and as signed out at the interval; the
    /// browser that connected reads as signed in. The host runs on a test clock, so the test does not wait.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_Connect_IssuesTheCookieAgainAndEndsEveryOtherSession()
    {
        var clock = new TestClock(now: TimeProvider.System.GetUtcNow());
        await using var host = new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithAPasswordAsync(host: host, client: client);
        await TestAccounts.SignInAsync(client: otherBrowser, email: Email);
        string stampBefore = await ReadStampAsync(host: host, accountId: accountId);

        using HttpResponseMessage answer = await GoogleFlow.ConnectAsync(
                client: client,
                email: GoogleEmail,
                subject: Subject);
        clock.Advance(by: _interval - _oneSecond);
        string? otherWithinTheInterval = await GoogleFlow.SignedInEmailAsync(client: otherBrowser);
        clock.Advance(by: _oneSecond);
        string? otherAtTheInterval = await GoogleFlow.SignedInEmailAsync(client: otherBrowser);
        string? thisBrowser = await GoogleFlow.SignedInEmailAsync(client: client);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: AccountPageWith(code: GoogleResultCodes.Connected));
        GoogleFlow.Sets(response: answer, name: GoogleFlow.SessionCookie).ShouldBeTrue();
        string stampAfter = await ReadStampAsync(host: host, accountId: accountId);
        string.Equals(a: stampAfter, b: stampBefore, comparisonType: StringComparison.Ordinal).ShouldBeFalse();
        otherWithinTheInterval.ShouldBe(expected: Email);
        otherAtTheInterval.ShouldBeNull();
        thisBrowser.ShouldBe(expected: Email);
    }

    /// <summary>
    /// No connect starts a sign-up or makes an account, however it ends: the answer does not set the cookie of
    /// a pending sign-up, no account exists for the address of the Google account, and the host stores as many
    /// accounts as before the callback.
    /// </summary>
    /// <param name="outcome">How the connect ends.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(Connects)]
    [InlineData(InUse)]
    [InlineData(Cancels)]
    [InlineData(RefusedCode)]
    [InlineData(OtherState)]
    [InlineData(SignedOut)]
    public async Task Callback_ConnectAnyOutcome_SetsNoPendingSignUpCookieAndMakesNoAccount(string outcome)
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Begun begun = await ArrangeAsync(host: host, client: client, outcome: outcome);
        int accountsBefore = await CountAccountsAsync(host: host);

        using HttpResponseMessage answer = await client.GetAsync(
                requestUri: CallbackOf(begun: begun, outcome: outcome),
                cancellationToken: Token);

        _ = GoogleFlow.LocationOf(response: answer);
        GoogleFlow.Sets(response: answer, name: GoogleFlow.PendingSignUpCookie).ShouldBeFalse();
        (await GoogleFlow.FindAccountAsync(factory: host, email: GoogleEmail)).ShouldBeNull();
        (await CountAccountsAsync(host: host)).ShouldBe(expected: accountsBefore);
    }

    /// <summary>
    /// A connect always ends on the account page of the app under the public address of the host, however it
    /// ends and whatever the <c>Host</c> header of the request says: the answer is the status 302 to the
    /// account page with the result as its one value, without a body and a media type, it may not be stored,
    /// and it deletes the flow cookie.
    /// </summary>
    /// <param name="outcome">How the connect ends.</param>
    /// <param name="code">The result the address of the account page carries.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(Connects, GoogleResultCodes.Connected)]
    [InlineData(InUse, GoogleResultCodes.GoogleInUse)]
    [InlineData(Cancels, GoogleResultCodes.Cancelled)]
    [InlineData(RefusedCode, GoogleResultCodes.Failed)]
    [InlineData(OtherState, GoogleResultCodes.Failed)]
    [InlineData(SignedOut, GoogleResultCodes.Failed)]
    public async Task Callback_ConnectAnyOutcome_RedirectsUnderThePublicAddressToTheAccountPage(
            string outcome,
            string code)
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Begun begun = await ArrangeAsync(host: host, client: client, outcome: outcome);
        using var request = new HttpRequestMessage(
                method: HttpMethod.Get,
                requestUri: CallbackOf(begun: begun, outcome: outcome));
        request.Headers.Host = OtherHost;

        using HttpResponseMessage answer = await client.SendAsync(request: request, cancellationToken: Token);

        string location = GoogleFlow.LocationOf(response: answer);
        location.ShouldBe(expected: AccountPageWith(code: code));
        location.ShouldNotContain(expected: OtherHost);
        GoogleFlow.QueryOf(address: location).Keys.ShouldBe(expected: [GoogleResultCodes.QueryName]);
        (await answer.Content.ReadAsByteArrayAsync(cancellationToken: Token)).ShouldBeEmpty();
        answer.Content.Headers.ContentType.ShouldBeNull();
        answer.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.FlowCookie).ShouldBeTrue();
    }

    /// <summary>
    /// A callback of a connect over the limit of callbacks is answered as every callback over the limit: a
    /// redirect under the public address, to the sign-in page with the result <c>failed</c>, never a bare 429.
    /// It links nothing, ends the flow and leaves the session as it is.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ConnectOverTheLimit_RedirectsUnderThePublicAddressAndLinksNothing()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> host = shared.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: CallbackPermitLimitKey, value: "2"));
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await SignInWithAPasswordAsync(host: host, client: client);
        Begun begun = await BeginAsync(client: client, body: GoogleFlow.ConnectBody());
        using HttpResponseMessage first = await otherBrowser.GetAsync(
                requestUri: ApiRoutes.AccountGoogleCallback,
                cancellationToken: Token);
        using HttpResponseMessage second = await otherBrowser.GetAsync(
                requestUri: ApiRoutes.AccountGoogleCallback,
                cancellationToken: Token);

        using HttpResponseMessage answer = await GoogleFlow.CallbackAsync(client: client, address: begun.Callback);

        GoogleFlow.LocationOf(response: first).ShouldBe(expected: SignInPageWithFailed);
        GoogleFlow.LocationOf(response: second).ShouldBe(expected: SignInPageWithFailed);
        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: SignInPageWithFailed);
        (await answer.Content.ReadAsByteArrayAsync(cancellationToken: Token)).ShouldBeEmpty();
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.FlowCookie).ShouldBeTrue();
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await HasGoogleLinkAsync(host: host, accountId: accountId)).ShouldBeFalse();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// A connect sends no notice. The account of the test was made without an e-mail, through the ports of the
    /// host; after its connect the host stores no mail stamp and no row of the e-mail queue, and its mail
    /// folder holds no e-mail.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_Connect_QueuesNoMail()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await AddPasswordAccountWithoutMailAsync(host: host);
        await TestAccounts.SignInAsync(client: client, email: Email);

        using HttpResponseMessage answer = await GoogleFlow.ConnectAsync(
                client: client,
                email: GoogleEmail,
                subject: Subject);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: AccountPageWith(code: GoogleResultCodes.Connected));
        (await LinkedAccountOfAsync(host: host, subject: Subject)).ShouldBe(expected: accountId);
        (await ReadAsync<AccountMailStamp>(host: host)).ShouldBeEmpty();
        (await ReadAsync<OutboxMessage>(host: host)).ShouldBeEmpty();
        CaughtMail.ReadAll(folder: host.MailFolder).ShouldBeEmpty();
    }

    /// <summary>
    /// No value of a connect reaches a log, whatever the level. On a host that writes every level, a connect
    /// that links and one that is refused because the Google account is in use leave no log entry with the
    /// code, the state value, the nonce, the PKCE verifier, the subject of the Google account or the value of a
    /// cookie of the trip.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ConnectAnyOutcome_WritesNoSecretToALog()
    {
        using var logs = new EveryLogLine();
        await using var shared = new ResumeApiFactory(
                testServices: services => services.AddSingleton<ILoggerProvider>(implementationInstance: logs));
        await using WebApplicationFactory<Program> host = shared.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: DefaultLogLevelKey, value: EveryLevel));
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        _ = await SignInWithAPasswordAsync(host: host, client: client);
        _ = await SignInWithAPasswordAsync(host: host, client: otherBrowser, email: OtherEmail);

        string[] ofTheConnect = await ConnectAndTellTheSecretsAsync(
                host: host,
                client: client,
                code: GoogleResultCodes.Connected);
        string[] ofTheRefusal = await ConnectAndTellTheSecretsAsync(
                host: host,
                client: otherBrowser,
                code: GoogleResultCodes.GoogleInUse);

        logs.Lines.ShouldNotBeEmpty();
        string[] secrets = [Subject, .. ofTheConnect, .. ofTheRefusal];
        foreach (string secret in secrets)
        {
            secret.ShouldNotBeNullOrWhiteSpace();
            logs.Lines
                    .Where(predicate: line => line.Contains(value: secret, comparisonType: StringComparison.Ordinal))
                    .ShouldBeEmpty();
        }
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "grace.hopper@example.test";
    private const string GoogleEmail = "ada.at.google@example.test";
    private const string Subject = "google-subject-of-ada-000000000001";
    private const string OtherSubject = "google-subject-of-ada-000000000002";
    private const string EarlierSubject = "google-subject-of-ada-000000000000";
    private const string ReturnPath = "/resumes/42?tab=history";
    private const string OtherHost = "other-site.example";
    private const string Connects = "the connect is made";
    private const string InUse = "the Google account is linked to another account";
    private const string Cancels = "the person cancelled";
    private const string RefusedCode = "a code the provider refuses";
    private const string OtherState = "another state";
    private const string SignedOut = "the user signed out";
    private const string CodeName = "code";
    private const string StateName = "state";
    private const string AddressMember = "address";
    private const string HasPasswordMember = "hasPassword";
    private const string HasGoogleMember = "hasGoogle";
    private const string ProblemMediaType = "application/problem+json";
    private const string TokenPath = "/dev/google-stand-in/token";
    private const string ClientIdKey = "Google:ClientId";
    private const string ClientSecretKey = "Google:ClientSecret";
    private const string CallbackPermitLimitKey = "RateLimits:GoogleCallback:PermitLimit";
    private const string DefaultLogLevelKey = "Logging:LogLevel:Default";
    private const string EveryLevel = "Trace";
    private const string SignInPageWithFailed =
            GoogleFlow.SignInPage + "?" + GoogleResultCodes.QueryName + "=" + GoogleResultCodes.Failed;

    private static readonly TimeSpan _interval = TimeSpan.FromMinutes(minutes: 5);
    private static readonly TimeSpan _oneSecond = TimeSpan.FromSeconds(seconds: 1);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static string AccountPageWith(string code)
    {
        return $"{GoogleFlow.AccountPage}?{GoogleResultCodes.QueryName}={code}";
    }

    private static string Changed(string value)
    {
        int middle = value.Length / 2;
        char other = value[middle] == 'A' ? 'B' : 'A';
        return string.Concat(str0: value[..middle], str1: other.ToString(), str2: value[(middle + 1)..]);
    }

    private static string CallbackPath(string code, string state)
    {
        var values = new Dictionary<string, string?>(comparer: StringComparer.Ordinal)
        {
            [CodeName] = code,
            [StateName] = state,
        };
        return QueryHelpers.AddQueryString(uri: ApiRoutes.AccountGoogleCallback, queryString: values);
    }

    private static string CallbackOf(Begun begun, string outcome)
    {
        return outcome switch
        {
            RefusedCode => CallbackPath(code: Changed(value: begun.Code), state: begun.State),
            OtherState => CallbackPath(code: begun.Code, state: Changed(value: begun.State)),
            _ => begun.Callback.PathAndQuery,
        };
    }

    private static GoogleFlowState FlowOf(WebApplicationFactory<Program> host, Begun begun)
    {
        var browser = new DefaultHttpContext();
        browser.Request.Headers.Cookie = $"{GoogleFlow.FlowCookie}={begun.FlowCookie}";
        return host.Services.GetRequiredService<GoogleCookies>().TakeFlow(httpContext: browser).ShouldNotBeNull();
    }

    private static async Task ShouldBeProblemAsync(HttpResponseMessage answer, HttpStatusCode statusCode, string code)
    {
        answer.StatusCode.ShouldBe(expected: statusCode);
        answer.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe(expected: ProblemMediaType);
        JsonNode body = (await answer.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: Token)).ShouldNotBeNull();
        body["code"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: code);
        answer.Headers.Location.ShouldBeNull();
    }

    private static async Task<HttpResponseMessage> PostStartAsync(HttpClient client, JsonObject body)
    {
        return await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountGoogleStart,
                value: body,
                cancellationToken: Token);
    }

    private static async Task<Guid> SignInWithAPasswordAsync(
            WebApplicationFactory<Program> host,
            HttpClient client,
            string email = Email)
    {
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: host, client: client, email: email);
        await TestAccounts.SignInAsync(client: client, email: email);
        return accountId;
    }

    private static async Task SignOutAsync(HttpClient client)
    {
        using HttpResponseMessage response = await client.PostAsync(
                requestUri: ApiRoutes.AccountSignOut,
                content: null,
                cancellationToken: Token);
        response.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    private static async Task<JsonNode> WaysInAsync(HttpClient client)
    {
        using HttpResponseMessage response = await client.GetAsync(
                requestUri: ApiRoutes.AccountSignInMethods,
                cancellationToken: Token);
        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: Token)).ShouldNotBeNull();
    }

    private static async Task<Begun> BeginAsync(HttpClient client, JsonObject body, bool cancel = false)
    {
        using HttpResponseMessage started = await PostStartAsync(client: client, body: body);
        started.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        JsonNode? answer = await started.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: Token);
        string flowCookie = GoogleFlow.CookieValueOf(
                setCookie: GoogleFlow.SetCookieOf(response: started, name: GoogleFlow.FlowCookie).ShouldNotBeNull());
        Uri callback = await StandInPage.SubmitAsync(
                client: client,
                address: answer.ShouldNotBeNull()[AddressMember].ShouldNotBeNull().GetValue<string>(),
                email: GoogleEmail,
                subject: Subject,
                cancel: cancel);
        return new Begun(callback: callback, flowCookie: flowCookie);
    }

    private static async Task<Begun> ArrangeAsync(
            WebApplicationFactory<Program> host,
            HttpClient client,
            string outcome)
    {
        _ = await SignInWithAPasswordAsync(host: host, client: client);
        if (string.Equals(a: outcome, b: InUse, comparisonType: StringComparison.Ordinal))
        {
            _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: OtherEmail, subject: Subject);
        }

        Begun begun = await BeginAsync(
                client: client,
                body: GoogleFlow.ConnectBody(),
                cancel: string.Equals(a: outcome, b: Cancels, comparisonType: StringComparison.Ordinal));
        if (string.Equals(a: outcome, b: SignedOut, comparisonType: StringComparison.Ordinal))
        {
            await SignOutAsync(client: client);
        }

        return begun;
    }

    private static async Task<string[]> ConnectAndTellTheSecretsAsync(
            WebApplicationFactory<Program> host,
            HttpClient client,
            string code)
    {
        Begun begun = await BeginAsync(client: client, body: GoogleFlow.ConnectBody());
        GoogleFlowState flow = FlowOf(host: host, begun: begun);

        using HttpResponseMessage answer = await GoogleFlow.CallbackAsync(client: client, address: begun.Callback);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: AccountPageWith(code: code));
        string? session = GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie);
        string[] issued = session is null ? [] : [GoogleFlow.CookieValueOf(setCookie: session)];
        return [begun.Code, begun.State, begun.FlowCookie, flow.Nonce, flow.CodeVerifier, .. issued];
    }

    private static async Task ShouldStillRedeemAsync(
            WebApplicationFactory<Program> host,
            HttpClient client,
            Begun begun)
    {
        GoogleFlowState flow = FlowOf(host: host, begun: begun);
        IConfiguration settings = host.Services.GetRequiredService<IConfiguration>();
        var form = new Dictionary<string, string>(comparer: StringComparer.Ordinal)
        {
            ["grant_type"] = "authorization_code",
            [CodeName] = begun.Code,
            ["client_id"] = settings[key: ClientIdKey].ShouldNotBeNull(),
            ["client_secret"] = settings[key: ClientSecretKey].ShouldNotBeNull(),
            ["redirect_uri"] = GoogleFlow.PublicAddress + ApiRoutes.AccountGoogleCallback,
            ["code_verifier"] = flow.CodeVerifier,
        };
        using var content = new FormUrlEncodedContent(nameValueCollection: form);
        using HttpResponseMessage response = await client.PostAsync(
                requestUri: TokenPath,
                content: content,
                cancellationToken: Token);
        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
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

    private static async Task LinkThroughThePortAsync(
            WebApplicationFactory<Program> host,
            Guid accountId,
            string subject)
    {
        await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
        IAccountLoginStore logins = scope.ServiceProvider.GetRequiredService<IAccountLoginStore>();
        LoginChangeResultDto linked = await logins.AddLoginAsync(
                accountId: accountId,
                provider: AccountLoginProviders.Google,
                providerKey: subject,
                securityStamp: await TestAccounts.SecurityStampOfAsync(factory: host, accountId: accountId),
                cancellationToken: Token);
        linked.Outcome.ShouldBe(expected: LoginChangeOutcome.Done);
    }

    private static async Task<Guid> AddPasswordAccountWithoutMailAsync(WebApplicationFactory<Program> host)
    {
        Guid accountId = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: EarlierSubject);
        await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
        IAccountLoginStore logins = scope.ServiceProvider.GetRequiredService<IAccountLoginStore>();
        LoginChangeResultDto added = await logins.AddPasswordAsync(
                accountId: accountId,
                password: TestAccounts.Password,
                securityStamp: await TestAccounts.SecurityStampOfAsync(factory: host, accountId: accountId),
                cancellationToken: Token);
        LoginChangeResultDto unlinked = await logins.RemoveLoginAsync(
                accountId: accountId,
                provider: AccountLoginProviders.Google,
                securityStamp: added.SecurityStamp.ShouldNotBeNull(),
                cancellationToken: Token);
        added.Outcome.ShouldBe(expected: LoginChangeOutcome.Done);
        unlinked.Outcome.ShouldBe(expected: LoginChangeOutcome.Done);
        return accountId;
    }

    private static async Task<string> ReadStampAsync(WebApplicationFactory<Program> host, Guid accountId)
    {
        StoredAccount[] accounts = await ReadAsync<StoredAccount>(host: host);
        return accounts.Single(predicate: account => account.Id == accountId).SecurityStamp.ShouldNotBeNull();
    }

    private static async Task<int> CountAccountsAsync(WebApplicationFactory<Program> host)
    {
        return (await ReadAsync<StoredAccount>(host: host)).Length;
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

    private sealed class Begun
    {
        internal Begun(Uri callback, string flowCookie)
        {
            Callback = callback;
            FlowCookie = flowCookie;
            Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(queryString: callback.Query);
            Code = query.TryGetValue(key: CodeName, value: out StringValues code) ? code.ToString() : string.Empty;
            State = query[StateName].ToString();
        }

        internal Uri Callback { get; }

        internal string FlowCookie { get; }

        internal string Code { get; }

        internal string State { get; }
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
