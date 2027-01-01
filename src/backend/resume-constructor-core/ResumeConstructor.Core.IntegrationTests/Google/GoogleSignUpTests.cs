using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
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
/// Proofs of the two routes that finish a sign-up with Google, on the real host with the Google stand-in. A
/// browser signs in at the stand-in with a Google account no account is linked to and is sent to the page of
/// the app that finishes a sign-up, with the cookie of a pending sign-up. The route
/// <c>GET /api/account/google/pending-sign-up</c> tells that page whose sign-up is pending, and only reads the
/// cookie. The route <c>POST /api/account/google/sign-up</c> makes the account when the visitor accepts the two
/// documents: an account whose address is verified from the start, with no password, with its two consents,
/// the language the app sent and the link to the Google account, and it signs that account in. Who signs up
/// comes from the cookie alone, never from the body.
/// </summary>
public sealed class GoogleSignUpTests
{
    /// <summary>
    /// After a callback that started a sign-up, the pending route answers 200 as JSON with the state
    /// <c>Pending</c> and the address the stand-in was given, and the answer may not be stored.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetPendingSignUp_AfterACallbackForANewAddress_AnswersPendingWithTheAddress()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);

        using HttpResponseMessage answer = await GetPendingAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        answer.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe(expected: JsonMediaType);
        answer.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        JsonObject body = await BodyOfAsync(answer: answer);
        TextOf(node: body[StateMember]).ShouldBe(expected: Pending);
        TextOf(node: body[EmailMember]).ShouldBe(expected: Email);
        body.Count.ShouldBe(expected: 2);
    }

    /// <summary>
    /// A browser without the cookie of a pending sign-up gets 200 with the state <c>None</c> and no member for
    /// an address, and the answer may not be stored.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetPendingSignUp_WithoutTheCookie_AnswersNone()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        using HttpResponseMessage answer = await GetPendingAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        answer.Headers.CacheControl.ShouldNotBeNull().NoStore.ShouldBeTrue();
        JsonObject body = await BodyOfAsync(answer: answer);
        TextOf(node: body[StateMember]).ShouldBe(expected: None);
        body.ContainsKey(propertyName: EmailMember).ShouldBeFalse();
        body.Count.ShouldBe(expected: 1);
    }

    /// <summary>
    /// The age of a pending sign-up is counted on the clock of the service from the time inside the cookie:
    /// one second before the fifteen minutes of the setting <c>Google:SignUpLifetime</c> have passed the
    /// sign-up is pending, and when they have passed it reads as none, with no address.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetPendingSignUp_CookieOlderThanItsLifetime_AnswersNone()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory host = CreateHost(clock: clock);
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);

        clock.Advance(by: _signUpLifetime - _oneSecond);
        using HttpResponseMessage young = await GetPendingAsync(client: client);
        clock.Advance(by: _oneSecond);
        using HttpResponseMessage old = await GetPendingAsync(client: client);

        TextOf(node: (await BodyOfAsync(answer: young))[StateMember]).ShouldBe(expected: Pending);
        JsonObject body = await BodyOfAsync(answer: old);
        TextOf(node: body[StateMember]).ShouldBe(expected: None);
        body.ContainsKey(propertyName: EmailMember).ShouldBeFalse();
    }

    /// <summary>
    /// The pending route only reads the cookie: no answer sets, renews or deletes a cookie, neither for a
    /// sign-up that is pending nor for a cookie that is too old, and a second request is answered like the
    /// first.
    /// </summary>
    /// <param name="old">Whether the cookie is older than its lifetime when the route is asked.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetPendingSignUp_AnyAnswer_KeepsTheCookie(bool old)
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory host = CreateHost(clock: clock);
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);
        clock.Advance(by: old ? _signUpLifetime : _oneSecond);

        using HttpResponseMessage first = await GetPendingAsync(client: client);
        using HttpResponseMessage second = await GetPendingAsync(client: client);

        HttpResponseMessage[] answers = [first, second];
        foreach (HttpResponseMessage answer in answers)
        {
            answer.Headers.Contains(name: SetCookieHeader).ShouldBeFalse();
            TextOf(node: (await BodyOfAsync(answer: answer))[StateMember]).ShouldBe(expected: old ? None : Pending);
        }
    }

    /// <summary>
    /// A visitor who came back from Google and accepts the two documents gets 204 with no body. The answer sets
    /// the session cookie and deletes the cookie of a pending sign-up, with the path it was set with: the
    /// session route then answers that the browser is signed in with the address of Google, and the pending
    /// route that no sign-up is pending.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_Accepted_Returns204SetsTheSessionCookieAndDeletesThePendingCookie()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        (await answer.Content.ReadAsByteArrayAsync(cancellationToken: Token)).ShouldBeEmpty();
        GoogleFlow.Sets(response: answer, name: GoogleFlow.SessionCookie).ShouldBeTrue();
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.PendingSignUpCookie).ShouldBeTrue();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
        using HttpResponseMessage pending = await GetPendingAsync(client: client);
        TextOf(node: (await BodyOfAsync(answer: pending))[StateMember]).ShouldBe(expected: None);
    }

    /// <summary>
    /// The account of a sign-up with Google is stored as the rule says: one account with the address Google
    /// reported, in the letter case Google sent, verified from the start and with no password hash; the
    /// language of the request; an id that is a version 7 Guid; the time of the acceptance on the clock of the
    /// service; one consent per document with the current version names and that time; and one link with the
    /// provider <c>Google</c> and the subject of the stand-in. No e-mail is queued, no mail stamp exists and no
    /// e-mail is caught.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_Accepted_StoresAVerifiedAccountWithoutAPassword()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory host = CreateHost(clock: clock);
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: MixedCaseEmail, subject: Subject);
        clock.Advance(by: _oneMinute);

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(
                client: client,
                body: GoogleFlow.SignUpBody(language: OtherLanguage));

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        DateTimeOffset accepted = _start + _oneMinute;
        StoredAccount account = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();
        account.Email.ShouldBe(expected: MixedCaseEmail);
        account.EmailConfirmed.ShouldBeTrue();
        account.PasswordHash.ShouldBeNull();
        account.Language.ShouldBe(expected: OtherLanguage);
        account.CreatedAt.ShouldBe(expected: accepted);
        account.Id.Version.ShouldBe(expected: 7);
        AccountConsent[] consents = await ReadAsync<AccountConsent>(host: host);
        consents.Length.ShouldBe(expected: 2);
        ShouldHoldConsent(consents: consents, account: account, kind: DocumentKind.Terms, accepted: accepted);
        ShouldHoldConsent(consents: consents, account: account, kind: DocumentKind.Privacy, accepted: accepted);
        await ShouldHoldOneLinkAsync(host: host, accountId: account.Id, subject: Subject);
        (await ReadAsync<OutboxMessage>(host: host)).ShouldBeEmpty();
        (await ReadAsync<AccountMailStamp>(host: host)).ShouldBeEmpty();
        CaughtMail.ReadAll(folder: host.MailFolder).ShouldBeEmpty();
    }

    /// <summary>
    /// A user who signed up with Google and later signs in with the same Google account, in another browser,
    /// reaches the same account: the callback signs it in, and the address still has its one account with the
    /// id the sign-up gave it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_ThenAGoogleSignIn_OpensTheSameAccount()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient otherBrowser = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);
        using HttpResponseMessage signedUp = await GoogleFlow.AcceptAsync(client: client);
        AccountDto made = (await GoogleFlow.FindAccountAsync(factory: host, email: Email)).ShouldNotBeNull();

        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(
                client: otherBrowser,
                email: Email,
                subject: Subject);

        signedUp.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: GoogleFlow.SignInPage);
        GoogleFlow.Sets(response: answer, name: GoogleFlow.SessionCookie).ShouldBeTrue();
        (await GoogleFlow.SignedInEmailAsync(client: otherBrowser)).ShouldBe(expected: Email);
        StoredAccount account = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();
        account.Id.ShouldBe(expected: made.Id);
    }

    /// <summary>
    /// Who signs up comes from the protected cookie alone. A body that also names another address and another
    /// subject, under every member name a caller might try, is accepted like a body without them, and the
    /// account has the address and the subject of the cookie: nothing is made for the address or the subject
    /// of the body.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_BodyNamesAnotherAddressOrSubject_IsIgnored()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);
        JsonObject body = GoogleFlow.SignUpBody();
        foreach (string member in _addressMembers)
        {
            body[member] = OtherEmail;
        }

        foreach (string member in _subjectMembers)
        {
            body[member] = OtherSubject;
        }

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(client: client, body: body);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        StoredAccount account = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();
        account.Email.ShouldBe(expected: Email);
        await ShouldHoldOneLinkAsync(host: host, accountId: account.Id, subject: Subject);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
        (await GoogleFlow.FindAccountAsync(factory: host, email: OtherEmail)).ShouldBeNull();
    }

    /// <summary>
    /// The address of the new account is the address Google reported without the blanks around it, in the
    /// letter case Google sent: a pending sign-up whose address has blanks around it makes an account whose
    /// stored address has none.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_AddressWithBlanksAround_IsStoredTrimmed()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = CreateBrowserWith(host: host, subject: Subject, email: $"  {MixedCaseEmail}\t ");

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        StoredAccount account = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();
        account.Email.ShouldBe(expected: MixedCaseEmail);
    }

    /// <summary>
    /// A sign-up without the acceptance of the two documents answers 400 as <c>application/problem+json</c>
    /// with the code <c>ValidationFailed</c> and one field error, <c>Required</c> on
    /// <c>acceptsDocuments</c>. No account is made and nobody is signed in. The cookie of a pending sign-up is
    /// kept, so the visitor ticks the box and tries again: that sign-up answers 204.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_WithoutTheAcceptance_Returns400WithRequiredAndMakesNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(
                client: client,
                body: GoogleFlow.SignUpBody(acceptsDocuments: false));
        StoredAccount[] afterTheRefusal = await ReadAsync<StoredAccount>(host: host);
        using HttpResponseMessage again = await GoogleFlow.AcceptAsync(client: client);

        JsonObject problem = await ProblemOfAsync(
                answer: answer,
                statusCode: HttpStatusCode.BadRequest,
                code: ValidationFailed);
        ErrorsOf(problem: problem).ShouldBe(expected: ["acceptsDocuments:Required:none"]);
        afterTheRefusal.ShouldBeEmpty();
        answer.Headers.Contains(name: SetCookieHeader).ShouldBeFalse();
        again.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();
    }

    /// <summary>
    /// A sign-up that names another version of the terms of service, or of the privacy policy, than the
    /// current one answers 409 as <c>application/problem+json</c> with the code <c>DocumentsChanged</c> and no
    /// field errors. Nothing is made, and the cookie of a pending sign-up is kept.
    /// </summary>
    /// <param name="termsVersion">The version name of the terms of service of the request.</param>
    /// <param name="privacyVersion">The version name of the privacy policy of the request.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(OldVersion, TestAccounts.PrivacyVersion)]
    [InlineData(TestAccounts.DocumentVersion, OldVersion)]
    [InlineData(TestAccounts.DocumentVersion, TestAccounts.DocumentVersion)]
    public async Task PostGoogleSignUp_OtherVersionNames_Returns409DocumentsChanged(
            string termsVersion,
            string privacyVersion)
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(
                client: client,
                body: GoogleFlow.SignUpBody(termsVersion: termsVersion, privacyVersion: privacyVersion));

        JsonObject problem = await ProblemOfAsync(
                answer: answer,
                statusCode: HttpStatusCode.Conflict,
                code: DocumentsChanged);
        problem.ContainsKey(propertyName: ErrorsMember).ShouldBeFalse();
        answer.Headers.Contains(name: SetCookieHeader).ShouldBeFalse();
        (await ReadAsync<StoredAccount>(host: host)).ShouldBeEmpty();
        using HttpResponseMessage pending = await GetPendingAsync(client: client);
        TextOf(node: (await BodyOfAsync(answer: pending))[StateMember]).ShouldBe(expected: Pending);
    }

    /// <summary>
    /// A language code of another shape than the one the password sign-up accepts answers 400 with the code
    /// <c>ValidationFailed</c> and the field error <c>Invalid</c> on <c>language</c>, and nothing is made.
    /// </summary>
    /// <param name="language">The language code of the request.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData("")]
    [InlineData("EN")]
    [InlineData("english")]
    [InlineData("en_US")]
    public async Task PostGoogleSignUp_UnknownLanguage_Returns400ValidationFailed(string language)
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(
                client: client,
                body: GoogleFlow.SignUpBody(language: language));

        JsonObject problem = await ProblemOfAsync(
                answer: answer,
                statusCode: HttpStatusCode.BadRequest,
                code: ValidationFailed);
        ErrorsOf(problem: problem).ShouldBe(expected: ["language:Invalid:none"]);
        (await ReadAsync<StoredAccount>(host: host)).ShouldBeEmpty();
    }

    /// <summary>
    /// The rules of the fields are checked before the version names, and every broken rule is reported, in the
    /// order of the form: a sign-up without the acceptance, with a bad language code and with an old version
    /// name answers 400 with the two field errors, the acceptance first, and not 409.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_SeveralBrokenRules_ReportsTheFieldsBeforeTheVersions()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);
        JsonObject body = GoogleFlow.SignUpBody(
                acceptsDocuments: false,
                termsVersion: OldVersion,
                language: BadLanguageCode);

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(client: client, body: body);

        JsonObject problem = await ProblemOfAsync(
                answer: answer,
                statusCode: HttpStatusCode.BadRequest,
                code: ValidationFailed);
        ErrorsOf(problem: problem).ShouldBe(expected: ["acceptsDocuments:Required:none", "language:Invalid:none"]);
        (await ReadAsync<StoredAccount>(host: host)).ShouldBeEmpty();
    }

    /// <summary>
    /// A browser that never came back from Google has no pending sign-up: a body the product accepts answers
    /// 409 as <c>application/problem+json</c> with the code <c>GoogleSignUpExpired</c>, and no account is made.
    /// A body that breaks a rule is answered the same way, because without a pending sign-up there is nobody
    /// to sign up.
    /// </summary>
    /// <param name="acceptsDocuments">Whether the body carries the acceptance.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PostGoogleSignUp_WithoutThePendingCookie_Returns409GoogleSignUpExpired(bool acceptsDocuments)
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(
                client: client,
                body: GoogleFlow.SignUpBody(acceptsDocuments: acceptsDocuments));

        JsonObject problem = await ProblemOfAsync(
                answer: answer,
                statusCode: HttpStatusCode.Conflict,
                code: GoogleSignUpExpired);
        problem.ContainsKey(propertyName: ErrorsMember).ShouldBeFalse();
        (await ReadAsync<StoredAccount>(host: host)).ShouldBeEmpty();
    }

    /// <summary>
    /// The age of a pending sign-up is counted on the clock of the service: when the fifteen minutes of the
    /// setting <c>Google:SignUpLifetime</c> have passed since the callback, the sign-up answers 409 with the
    /// code <c>GoogleSignUpExpired</c>, makes nothing and deletes the cookie, which is of no use any more.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_PendingCookieOlderThanItsLifetime_Returns409GoogleSignUpExpired()
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory host = CreateHost(clock: clock);
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);
        clock.Advance(by: _signUpLifetime);

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(client: client);

        _ = await ProblemOfAsync(answer: answer, statusCode: HttpStatusCode.Conflict, code: GoogleSignUpExpired);
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.PendingSignUpCookie).ShouldBeTrue();
        (await ReadAsync<StoredAccount>(host: host)).ShouldBeEmpty();
    }

    /// <summary>
    /// A sign-up is finished once. A second request of the same browser after a success finds no pending
    /// sign-up and answers 409 with the code <c>GoogleSignUpExpired</c>; no second account is made, and the
    /// browser stays signed in as the account of the first request.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_SecondTimeAfterSuccess_Returns409GoogleSignUpExpired()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);
        using HttpResponseMessage first = await GoogleFlow.AcceptAsync(client: client);

        using HttpResponseMessage second = await GoogleFlow.AcceptAsync(client: client);

        first.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        _ = await ProblemOfAsync(answer: second, statusCode: HttpStatusCode.Conflict, code: GoogleSignUpExpired);
        GoogleFlow.Sets(response: second, name: GoogleFlow.SessionCookie).ShouldBeFalse();
        (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// A cookie of a pending sign-up that is sent again after its sign-up was finished, by a browser that kept
    /// a copy of it, makes no second account and signs nobody in: the Google account is linked by then, so
    /// the answer is 409 with the code <c>GoogleSignUpExpired</c>, and it deletes the cookie.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_CookieSentAgainAfterSuccess_Returns409GoogleSignUpExpired()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = CreateBrowserWith(host: host, subject: Subject, email: Email);
        using HttpResponseMessage first = await GoogleFlow.AcceptAsync(client: client);
        Guid made = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem().Id;

        using HttpResponseMessage second = await GoogleFlow.AcceptAsync(client: client);

        first.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        _ = await ProblemOfAsync(answer: second, statusCode: HttpStatusCode.Conflict, code: GoogleSignUpExpired);
        GoogleFlow.SetCookieOf(response: second, name: GoogleFlow.SessionCookie).ShouldBeNull();
        GoogleFlow.Deletes(response: second, name: GoogleFlow.PendingSignUpCookie).ShouldBeTrue();
        (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem().Id.ShouldBe(expected: made);
        (await ReadAsync<IdentityUserLogin<Guid>>(host: host)).ShouldHaveSingleItem();
    }

    /// <summary>
    /// When somebody signed up with a password for the address and verified it after the callback, the address
    /// belongs to that account: the sign-up with Google answers 409 with the code
    /// <c>GoogleSignUpExpired</c> and deletes the cookie of a pending sign-up. Nothing is changed: the account
    /// keeps its id and its password, gets no link, and nobody is signed in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_AddressVerifiedSinceTheCallback_Returns409GoogleSignUpExpiredAndChangesNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        using HttpClient owner = host.CreateClient();
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);
        Guid ownerId = await TestAccounts.CreateVerifiedAsync(factory: host, client: owner, email: Email);
        StoredAccount before = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(client: client);

        _ = await ProblemOfAsync(answer: answer, statusCode: HttpStatusCode.Conflict, code: GoogleSignUpExpired);
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.PendingSignUpCookie).ShouldBeTrue();
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        StoredAccount after = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();
        after.Id.ShouldBe(expected: ownerId);
        after.PasswordHash.ShouldNotBeNull().ShouldBe(expected: before.PasswordHash);
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        (await ReadAsync<IdentityUserLogin<Guid>>(host: host)).ShouldBeEmpty();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
    }

    /// <summary>
    /// When the Google account was linked to an account after the callback, the sign-up answers 409 with the
    /// code <c>GoogleSignUpExpired</c> and deletes the cookie of a pending sign-up. No account is made for
    /// the address of the pending sign-up, the link stays with the account that holds it, and nobody is signed
    /// in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_SubjectLinkedSinceTheCallback_Returns409GoogleSignUpExpired()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);
        Guid holder = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: OtherEmail, subject: Subject);

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(client: client);

        _ = await ProblemOfAsync(answer: answer, statusCode: HttpStatusCode.Conflict, code: GoogleSignUpExpired);
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.PendingSignUpCookie).ShouldBeTrue();
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem().Id.ShouldBe(expected: holder);
        await ShouldHoldOneLinkAsync(host: host, accountId: holder, subject: Subject);
        (await GoogleFlow.FindAccountAsync(factory: host, email: Email)).ShouldBeNull();
    }

    /// <summary>
    /// A pending sign-up whose values the product cannot store makes nothing and never reaches the store: a
    /// subject that is empty or longer than the 255 characters a link holds, and an address that is empty or
    /// is not an address, each answer 409 with the code <c>GoogleSignUpExpired</c> and delete the cookie.
    /// </summary>
    /// <param name="subject">The subject inside the cookie of the pending sign-up.</param>
    /// <param name="email">The address inside the cookie of the pending sign-up.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(SubjectOf256Characters, Email)]
    [InlineData("", Email)]
    [InlineData("   ", Email)]
    [InlineData(Subject, "")]
    [InlineData(Subject, "not-an-address")]
    public async Task PostGoogleSignUp_IdentityTheStoreCannotHold_Returns409GoogleSignUpExpiredAndMakesNothing(
            string subject,
            string email)
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = CreateBrowserWith(host: host, subject: subject, email: email);

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(client: client);

        _ = await ProblemOfAsync(answer: answer, statusCode: HttpStatusCode.Conflict, code: GoogleSignUpExpired);
        GoogleFlow.Deletes(response: answer, name: GoogleFlow.PendingSignUpCookie).ShouldBeTrue();
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await ReadAsync<StoredAccount>(host: host)).ShouldBeEmpty();
        (await ReadAsync<IdentityUserLogin<Guid>>(host: host)).ShouldBeEmpty();
    }

    /// <summary>
    /// A subject of exactly 255 characters, the greatest length a link holds and the greatest length the
    /// OpenID Connect rules allow, is accepted: the account is made and linked to it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_SubjectOfTheGreatestLength_IsAccepted()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = CreateBrowserWith(host: host, subject: SubjectOf255Characters, email: Email);

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        StoredAccount account = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();
        await ShouldHoldOneLinkAsync(host: host, accountId: account.Id, subject: SubjectOf255Characters);
    }

    /// <summary>
    /// The sign-up with Google changes something, so it needs the request header like every changing route: a
    /// request without it answers 400 with the code <c>RequestHeaderMissing</c>, makes nothing and leaves the
    /// cookie of a pending sign-up alone.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_WithoutTheRequestHeader_Returns400RequestHeaderMissing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);
        client.DefaultRequestHeaders.Remove(name: ApiHeaders.Request).ShouldBeTrue();

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(client: client);

        _ = await ProblemOfAsync(
                answer: answer,
                statusCode: HttpStatusCode.BadRequest,
                code: RequestHeaderMissing);
        answer.Headers.Contains(name: SetCookieHeader).ShouldBeFalse();
        (await ReadAsync<StoredAccount>(host: host)).ShouldBeEmpty();
    }

    /// <summary>
    /// The sign-up with Google is limited per client address by the setting <c>RateLimits:GoogleSignUp</c>. On
    /// a host whose limit is two, two refused sign-ups use it up, and the third request, which would be
    /// accepted, answers 429 as <c>application/problem+json</c> with the code <c>RateLimited</c> and a
    /// <c>Retry-After</c> header of a whole number of seconds above zero. It makes no account, signs nobody in
    /// and leaves the cookie of a pending sign-up alone.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_OverTheLimit_Returns429WithRetryAfter()
    {
        await using var shared = new ResumeApiFactory();
        await using WebApplicationFactory<Program> host = shared.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: SignUpPermitLimitKey, value: "2"));
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);
        JsonObject refused = GoogleFlow.SignUpBody(acceptsDocuments: false);
        using HttpResponseMessage first = await GoogleFlow.AcceptAsync(client: client, body: refused);
        using HttpResponseMessage second = await GoogleFlow.AcceptAsync(client: client, body: refused);

        using HttpResponseMessage third = await GoogleFlow.AcceptAsync(client: client);

        first.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        second.StatusCode.ShouldBe(expected: HttpStatusCode.BadRequest);
        _ = await ProblemOfAsync(answer: third, statusCode: HttpStatusCode.TooManyRequests, code: RateLimited);
        string retryAfter = third.Headers.GetValues(name: RetryAfterHeader).ShouldHaveSingleItem();
        int.Parse(s: retryAfter, provider: CultureInfo.InvariantCulture).ShouldBeGreaterThan(expected: 0);
        third.Headers.Contains(name: SetCookieHeader).ShouldBeFalse();
        (await ReadAsync<StoredAccount>(host: host)).ShouldBeEmpty();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
    }

    /// <summary>
    /// No refusal signs anybody in: a sign-up without the acceptance, with an old version name of either
    /// document, with a bad language code, without a pending sign-up, with one that is too old, for an address
    /// a verified account took since the callback and for a Google account that was linked since the callback
    /// each answer with a problem body and no session cookie, and the browser stays signed out.
    /// </summary>
    /// <param name="refusal">Which refusal the request meets.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(NoAcceptance)]
    [InlineData(OldTerms)]
    [InlineData(OldPrivacy)]
    [InlineData(BadLanguage)]
    [InlineData(NoPendingSignUp)]
    [InlineData(OldPendingSignUp)]
    [InlineData(AddressTaken)]
    [InlineData(SubjectLinked)]
    public async Task PostGoogleSignUp_AnyRefusal_SetsNoSessionCookie(string refusal)
    {
        var clock = new TestClock(now: _start);
        await using ResumeApiFactory host = CreateHost(clock: clock);
        using HttpClient client = GoogleFlow.CreateClient(factory: host);

        using HttpResponseMessage answer = await RefuseAsync(
                host: host,
                clock: clock,
                client: client,
                refusal: refusal);

        HttpStatusCode[] refusals = [HttpStatusCode.BadRequest, HttpStatusCode.Conflict];
        refusals.ShouldContain(expected: answer.StatusCode);
        answer.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe(expected: ProblemMediaType);
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
        (await ReadAsync<StoredAccount>(host: host))
                .Where(predicate: account => account.PasswordHash is null && IsTheAddress(account: account))
                .ShouldBeEmpty();
    }

    private const string Email = "ada.lovelace@example.test";
    private const string MixedCaseEmail = "Ada.Lovelace@Example.test";
    private const string OtherEmail = "grace.hopper@example.test";
    private const string Subject = "google-subject-of-ada-000000000001";
    private const string OtherSubject = "google-subject-of-grace-0000000002";
    private const string OtherLanguage = "es";
    private const string StateMember = "state";
    private const string EmailMember = "email";
    private const string Pending = "Pending";
    private const string None = "None";
    private const string JsonMediaType = "application/json";
    private const string ProblemMediaType = "application/problem+json";
    private const string SetCookieHeader = "Set-Cookie";
    private const string CookieHeader = "Cookie";
    private const string RetryAfterHeader = "Retry-After";
    private const string CodeMember = "code";
    private const string FieldMember = "field";
    private const string LimitMember = "limit";
    private const string ErrorsMember = "errors";
    private const string NoLimit = "none";
    private const string ValidationFailed = "ValidationFailed";
    private const string DocumentsChanged = "DocumentsChanged";
    private const string GoogleSignUpExpired = "GoogleSignUpExpired";
    private const string RequestHeaderMissing = "RequestHeaderMissing";
    private const string RateLimited = "RateLimited";
    private const string OldVersion = "2026-11-draft";
    private const string BadLanguageCode = "EN";
    private const string SignUpPermitLimitKey = "RateLimits:GoogleSignUp:PermitLimit";
    private const string NoAcceptance = "no acceptance";
    private const string OldTerms = "old terms";
    private const string OldPrivacy = "old privacy";
    private const string BadLanguage = "bad language";
    private const string NoPendingSignUp = "no pending sign-up";
    private const string OldPendingSignUp = "old pending sign-up";
    private const string AddressTaken = "address taken";
    private const string SubjectLinked = "subject linked";
    private const string SixteenCharacters = "0123456789abcdef";
    private const string SixtyFourCharacters =
            SixteenCharacters + SixteenCharacters + SixteenCharacters + SixteenCharacters;

    private const string FortyEightCharacters = SixteenCharacters + SixteenCharacters + SixteenCharacters;

    private const string SubjectOf255Characters =
            SixtyFourCharacters + SixtyFourCharacters + SixtyFourCharacters + FortyEightCharacters + "0123456789abcde";

    private const string SubjectOf256Characters = SubjectOf255Characters + "f";

    private static readonly string[] _addressMembers = ["email", "address", "userName"];

    private static readonly string[] _subjectMembers = ["subject", "sub", "providerKey"];

    private static readonly string[] _linkProperties = ["LoginProvider", "ProviderKey", "UserId"];

    private static readonly TimeSpan _signUpLifetime = TimeSpan.FromMinutes(minutes: 15);

    private static readonly TimeSpan _oneMinute = TimeSpan.FromMinutes(minutes: 1);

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

    /// <summary>
    /// Makes a browser that carries a cookie of a pending sign-up with the given subject and address, written
    /// by the cookie helper of the host as the callback writes it. The stand-in sends only well-formed values,
    /// so a test of other values writes the cookie itself. The client keeps no cookie of an answer and sends
    /// this one with every request, as a browser does that kept a copy of it.
    /// </summary>
    private static HttpClient CreateBrowserWith(ResumeApiFactory host, string subject, string email)
    {
        var written = new DefaultHttpContext();
        host.Services.GetRequiredService<GoogleCookies>().WritePendingSignUp(
                httpContext: written,
                subject: subject,
                email: email);
        string setCookie = written.Response.Headers.SetCookie.ToArray().ShouldHaveSingleItem().ShouldNotBeNull();
        HttpClient client = host.CreateClient(options: new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false,
        });
        client.DefaultRequestHeaders.Add(
                name: CookieHeader,
                value: $"{GoogleFlow.PendingSignUpCookie}={GoogleFlow.CookieValueOf(setCookie: setCookie)}");
        return client;
    }

    /// <summary>
    /// Brings the host and the browser into the state of one refusal and sends the sign-up that meets it.
    /// </summary>
    private static async Task<HttpResponseMessage> RefuseAsync(
            ResumeApiFactory host,
            TestClock clock,
            HttpClient client,
            string refusal)
    {
        if (!IsSame(refusal: refusal, other: NoPendingSignUp))
        {
            await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);
        }

        if (IsSame(refusal: refusal, other: OldPendingSignUp))
        {
            clock.Advance(by: _signUpLifetime);
        }

        if (IsSame(refusal: refusal, other: AddressTaken))
        {
            using HttpClient owner = host.CreateClient();
            _ = await TestAccounts.CreateVerifiedAsync(factory: host, client: owner, email: Email);
        }

        if (IsSame(refusal: refusal, other: SubjectLinked))
        {
            _ = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: OtherEmail, subject: Subject);
        }

        JsonObject body = refusal switch
        {
            NoAcceptance => GoogleFlow.SignUpBody(acceptsDocuments: false),
            OldTerms => GoogleFlow.SignUpBody(termsVersion: OldVersion),
            OldPrivacy => GoogleFlow.SignUpBody(privacyVersion: OldVersion),
            BadLanguage => GoogleFlow.SignUpBody(language: BadLanguageCode),
            _ => GoogleFlow.SignUpBody(),
        };
        return await GoogleFlow.AcceptAsync(client: client, body: body);
    }

    private static bool IsSame(string refusal, string other)
    {
        return string.Equals(a: refusal, b: other, comparisonType: StringComparison.Ordinal);
    }

    private static bool IsTheAddress(StoredAccount account)
    {
        return string.Equals(a: account.Email, b: Email, comparisonType: StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Expects a problem answer with the given status and code, as <c>application/problem+json</c>, and returns
    /// its body.
    /// </summary>
    private static async Task<JsonObject> ProblemOfAsync(
            HttpResponseMessage answer,
            HttpStatusCode statusCode,
            string code)
    {
        answer.StatusCode.ShouldBe(expected: statusCode);
        answer.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe(expected: ProblemMediaType);
        JsonNode? body = await answer.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: Token);
        JsonObject problem = body.ShouldNotBeNull().AsObject();
        TextOf(node: problem[CodeMember]).ShouldBe(expected: code);
        return problem;
    }

    /// <summary>Describes each field error of a problem body as <c>field:code:limit</c>, in its order.</summary>
    private static string[] ErrorsOf(JsonObject problem)
    {
        return problem[ErrorsMember] is JsonArray errors
                ? [.. errors.OfType<JsonObject>().Select(selector: Describe)]
                : [];
    }

    private static string Describe(JsonObject error)
    {
        string limit = error[LimitMember] is JsonNode node
                ? node.GetValue<int>().ToString(provider: CultureInfo.InvariantCulture)
                : NoLimit;
        return $"{TextOf(node: error[FieldMember])}:{TextOf(node: error[CodeMember])}:{limit}";
    }

    private static async Task<HttpResponseMessage> GetPendingAsync(HttpClient client)
    {
        return await client.GetAsync(requestUri: ApiRoutes.AccountGooglePendingSignUp, cancellationToken: Token);
    }

    private static async Task<JsonObject> BodyOfAsync(HttpResponseMessage answer)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        JsonNode? body = await answer.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: Token);
        return body.ShouldNotBeNull().AsObject();
    }

    private static string? TextOf(JsonNode? node)
    {
        return node?.GetValue<string>();
    }

    private static async Task<TEntity[]> ReadAsync<TEntity>(WebApplicationFactory<Program> host)
            where TEntity : class
    {
        IDbContextFactory<ResumeDbContext> contexts =
                host.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<TEntity>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }

    private static void ShouldHoldConsent(
            AccountConsent[] consents,
            StoredAccount account,
            DocumentKind kind,
            DateTimeOffset accepted)
    {
        AccountConsent consent = consents.Single(predicate: row => row.Kind == kind);
        consent.AccountId.ShouldBe(expected: account.Id);
        consent.Version.ShouldBe(
                expected: kind == DocumentKind.Terms ? TestAccounts.DocumentVersion : TestAccounts.PrivacyVersion);
        consent.AcceptedAt.ShouldBe(expected: accepted);
    }

    /// <summary>
    /// Expects that the database holds one link, of the given account to the given subject at Google, and that
    /// a link has no column but the provider, the subject and the account: nothing else of a Google account
    /// can be stored with it.
    /// </summary>
    private static async Task ShouldHoldOneLinkAsync(
            WebApplicationFactory<Program> host,
            Guid accountId,
            string subject)
    {
        IdentityUserLogin<Guid> link = (await ReadAsync<IdentityUserLogin<Guid>>(host: host)).ShouldHaveSingleItem();
        link.LoginProvider.ShouldBe(expected: AccountLoginProviders.Google);
        link.ProviderKey.ShouldBe(expected: subject);
        link.UserId.ShouldBe(expected: accountId);
        IDbContextFactory<ResumeDbContext> contexts =
                host.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        string[] stored =
        [
            .. context.Model.FindEntityType(type: typeof(IdentityUserLogin<Guid>)).ShouldNotBeNull()
                    .GetProperties()
                    .Select(selector: property => property.Name)
                    .Order(comparer: StringComparer.Ordinal),
        ];
        stored.ShouldBe(expected: _linkProperties);
    }
}
