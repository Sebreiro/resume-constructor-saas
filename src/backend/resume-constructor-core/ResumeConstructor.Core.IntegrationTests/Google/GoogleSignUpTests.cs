using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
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
    private const string SetCookieHeader = "Set-Cookie";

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

    private static async Task<TEntity[]> ReadAsync<TEntity>(ResumeApiFactory host)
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
    private static async Task ShouldHoldOneLinkAsync(ResumeApiFactory host, Guid accountId, string subject)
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
