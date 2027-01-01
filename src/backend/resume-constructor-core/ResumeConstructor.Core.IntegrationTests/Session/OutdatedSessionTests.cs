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
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Session;

/// <summary>
/// Proofs that a session a password reset ended changes no way in, also inside the interval of the stamp check,
/// in which that session still reads as signed in. Two browsers are signed in to one account: the other browser
/// holds the session that the owner wants to end, and the owner resets the password. Every route that adds or
/// removes a way in then refuses the other browser: the stored rows and the security stamp stay as the reset
/// left them, and the answer holds no new session. No test moves a clock, so every call is inside the interval.
/// </summary>
public sealed class OutdatedSessionTests
{
    /// <summary>
    /// An account has a password and a Google link, and its password was reset. A removal of the password and a
    /// disconnect of Google from the other browser are each answered 401 with the code <c>NotSignedIn</c>, and
    /// the answer deletes the session cookie. The password, the link and the security stamp stay. The browser
    /// read as signed in just before, so the refusal is not the answer of the stamp check.
    /// </summary>
    /// <param name="route">The route that removes a way in.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(ApiRoutes.AccountRemovePassword)]
    [InlineData(ApiRoutes.AccountGoogleUnlink)]
    public async Task PostWayInRemoval_AfterAPasswordReset_Returns401AndChangesNothing(string route)
    {
        await using var host = new ResumeApiFactory();
        using HttpClient owner = GoogleFlow.CreateClient(factory: host);
        using HttpClient other = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await AddAccountWithBothWaysAsync(host: host, client: owner);
        await TestAccounts.SignInAsync(client: other, email: Email);
        await ResetPasswordAsync(host: host, client: owner, accountId: accountId);
        WaysIn before = await ReadAsync(host: host);
        string? readsAs = await GoogleFlow.SignedInEmailAsync(client: other);

        using HttpResponseMessage answer = await other.PostAsync(
                requestUri: route,
                content: null,
                cancellationToken: Token);

        readsAs.ShouldBe(expected: Email);
        await ShouldEndTheSessionAsync(answer: answer);
        before.ShouldBeTheSameAs(other: await ReadAsync(host: host));
        (await GoogleFlow.SignedInEmailAsync(client: other)).ShouldBeNull();
    }

    /// <summary>
    /// An account has a Google link alone. The owner sets a password with a reset and then removes it, so the
    /// account has no password again. A password that the other browser, signed in before the reset, wants to add
    /// is answered 401 with the code <c>NotSignedIn</c>, the answer deletes the session cookie, and the account
    /// gets no password and keeps its security stamp.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSetPassword_AfterAPasswordReset_Returns401AndChangesNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient owner = GoogleFlow.CreateClient(factory: host);
        using HttpClient other = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await GoogleFlow.AddLinkedAccountAsync(factory: host, email: Email, subject: Subject);
        await SignInWithGoogleAsync(client: other, email: Email, subject: Subject);
        await ResetPasswordAsync(host: host, client: owner, accountId: accountId);
        await SignInWithGoogleAsync(client: owner, email: Email, subject: Subject);
        using HttpResponseMessage removed = await owner.PostAsync(
                requestUri: ApiRoutes.AccountRemovePassword,
                content: null,
                cancellationToken: Token);
        WaysIn before = await ReadAsync(host: host);

        using HttpResponseMessage answer = await SetPasswordAsync(client: other, password: OtherPassword);

        removed.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        await ShouldEndTheSessionAsync(answer: answer);
        before.ShouldBeTheSameAs(other: await ReadAsync(host: host));
        before.HasPassword.ShouldBeFalse();
    }

    /// <summary>
    /// A start of a connect from the other browser after the reset is answered 401 with the code
    /// <c>NotSignedIn</c>: the answer deletes the session cookie and sets no flow cookie, so no trip begins.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostStart_ConnectAfterAPasswordReset_Returns401AndSetsNoFlowCookie()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient owner = GoogleFlow.CreateClient(factory: host);
        using HttpClient other = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: host, client: owner, email: Email);
        await TestAccounts.SignInAsync(client: other, email: Email);
        await ResetPasswordAsync(host: host, client: owner, accountId: accountId);

        using HttpResponseMessage answer = await StartAConnectAsync(client: other);

        await ShouldEndTheSessionAsync(answer: answer);
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.FlowCookie).ShouldBeNull();
    }

    /// <summary>
    /// The other browser starts a connect and comes back from the identity provider after the owner has reset
    /// the password. The callback ends on the account page with the result <c>failed</c>, it gives no session
    /// cookie, and the account has no link and keeps its security stamp.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_ConnectWithAResetAfterTheStart_RedirectsWithFailedAndLinksNothing()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient owner = GoogleFlow.CreateClient(factory: host);
        using HttpClient other = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: host, client: owner, email: Email);
        await TestAccounts.SignInAsync(client: other, email: Email);
        Uri callback = await StandInPage.SubmitAsync(
                client: other,
                address: await GoogleFlow.StartAsync(client: other, body: GoogleFlow.ConnectBody()),
                email: OtherEmail,
                subject: OtherSubject);
        await ResetPasswordAsync(host: host, client: owner, accountId: accountId);
        WaysIn before = await ReadAsync(host: host);

        using HttpResponseMessage answer = await GoogleFlow.CallbackAsync(client: other, address: callback);

        GoogleFlow.LocationOf(response: answer).ShouldBe(expected: AccountPageWithFailed);
        GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldBeNull();
        before.ShouldBeTheSameAs(other: await ReadAsync(host: host));
        before.Links.ShouldBeEmpty();
    }

    /// <summary>
    /// The attack the comparison stands against, played whole. Somebody holds a session of an account that has a
    /// password, and the owner resets the password. That session then tries to connect a Google account of its
    /// own, with a trip that began before the reset and with a new one, and to remove the password of the owner.
    /// Nothing of it works: the Google account opens no account of the owner, the new password still signs the
    /// owner in, the session the owner opened after the reset goes on, and the other browser is signed out.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ConnectThenRemovePassword_FromASessionTheResetEnded_LeaveTheAccountToItsOwner()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient owner = GoogleFlow.CreateClient(factory: host);
        using HttpClient other = GoogleFlow.CreateClient(factory: host);
        using HttpClient later = GoogleFlow.CreateClient(factory: host);
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: host, client: owner, email: Email);
        await TestAccounts.SignInAsync(client: other, email: Email);
        Uri begunBefore = await StandInPage.SubmitAsync(
                client: other,
                address: await GoogleFlow.StartAsync(client: other, body: GoogleFlow.ConnectBody()),
                email: OtherEmail,
                subject: OtherSubject);
        await ResetPasswordAsync(host: host, client: owner, accountId: accountId);
        await SignInWithTheNewPasswordAsync(client: owner);

        using HttpResponseMessage connected = await GoogleFlow.CallbackAsync(client: other, address: begunBefore);
        using HttpResponseMessage removed = await other.PostAsync(
                requestUri: ApiRoutes.AccountRemovePassword,
                content: null,
                cancellationToken: Token);
        using HttpResponseMessage startedAgain = await StartAConnectAsync(client: other);
        using HttpResponseMessage withGoogle = await GoogleFlow.SignInAsync(
                client: later,
                email: OtherEmail,
                subject: OtherSubject);

        GoogleFlow.LocationOf(response: connected).ShouldBe(expected: AccountPageWithFailed);
        removed.IsSuccessStatusCode.ShouldBeFalse();
        startedAgain.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        GoogleFlow.Sets(response: withGoogle, name: GoogleFlow.SessionCookie).ShouldBeFalse();
        (await ReadAsync(host: host)).Links.ShouldBeEmpty();
        (await GoogleFlow.SignedInEmailAsync(client: other)).ShouldBeNull();
        (await GoogleFlow.SignedInEmailAsync(client: owner)).ShouldBe(expected: Email);
        await SignInWithTheNewPasswordAsync(client: later);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "somebody.else@example.test";
    private const string Subject = "google-subject-of-ada";
    private const string OtherSubject = "google-subject-of-somebody-else";
    private const string NewPassword = "Password-After-The-Reset-002";
    private const string OtherPassword = "Password-Of-Somebody-Else-003";
    private const string AccountPageWithFailed =
            GoogleFlow.AccountPage + "?" + GoogleResultCodes.QueryName + "=" + GoogleResultCodes.Failed;

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static async Task ShouldEndTheSessionAsync(HttpResponseMessage answer)
    {
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.Unauthorized);
        JsonNode body = (await answer.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: Token)).ShouldNotBeNull();
        body["code"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: "NotSignedIn");
        string cookie = GoogleFlow.SetCookieOf(response: answer, name: GoogleFlow.SessionCookie).ShouldNotBeNull();
        GoogleFlow.CookieValueOf(setCookie: cookie).ShouldBeEmpty();
    }

    private static async Task<Guid> AddAccountWithBothWaysAsync(ResumeApiFactory host, HttpClient client)
    {
        Guid accountId = await TestAccounts.CreateVerifiedAsync(factory: host, client: client, email: Email);
        await TestAccounts.SignInAsync(client: client, email: Email);
        using HttpResponseMessage connected = await GoogleFlow.ConnectAsync(
                client: client,
                email: Email,
                subject: Subject);
        GoogleFlow.Sets(response: connected, name: GoogleFlow.SessionCookie).ShouldBeTrue();
        return accountId;
    }

    private static async Task SignInWithGoogleAsync(HttpClient client, string email, string subject)
    {
        using HttpResponseMessage answer = await GoogleFlow.SignInAsync(client: client, email: email, subject: subject);
        GoogleFlow.Sets(response: answer, name: GoogleFlow.SessionCookie).ShouldBeTrue();
    }

    private static async Task SignInWithTheNewPasswordAsync(HttpClient client)
    {
        using HttpResponseMessage answer = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSignIn,
                value: new SignInRequestDto(email: Email, password: NewPassword),
                cancellationToken: Token);
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    private static async Task<HttpResponseMessage> StartAConnectAsync(HttpClient client)
    {
        return await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountGoogleStart,
                value: GoogleFlow.ConnectBody(),
                cancellationToken: Token);
    }

    private static async Task<HttpResponseMessage> SetPasswordAsync(HttpClient client, string password)
    {
        return await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSetPassword,
                value: new SetPasswordRequestDto(newPassword: password),
                cancellationToken: Token);
    }

    private static async Task ResetPasswordAsync(ResumeApiFactory host, HttpClient client, Guid accountId)
    {
        await using AsyncServiceScope scope = host.Services.CreateAsyncScope();
        IAccountStore accounts = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        string? token = await accounts.CreatePasswordResetTokenAsync(accountId: accountId, cancellationToken: Token);
        using HttpResponseMessage answer = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountResetPassword,
                value: new ResetPasswordRequestDto(
                        accountId: accountId.ToString(),
                        token: token.ShouldNotBeNull(),
                        newPassword: NewPassword),
                cancellationToken: Token);
        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    private static async Task<WaysIn> ReadAsync(ResumeApiFactory host)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                host.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        StoredAccount[] accounts = await context.Set<StoredAccount>()
                .AsNoTracking()
                .ToArrayAsync(cancellationToken: Token);
        IdentityUserLogin<Guid>[] links = await context.Set<IdentityUserLogin<Guid>>()
                .AsNoTracking()
                .ToArrayAsync(cancellationToken: Token);
        return new WaysIn(
                account: accounts.ShouldHaveSingleItem(),
                links: [.. links.Select(selector: link => $"{link.LoginProvider}:{link.ProviderKey}:{link.UserId}")]);
    }

    /// <summary>The ways into the one account of a host as they are stored, with its security stamp.</summary>
    private sealed class WaysIn
    {
        internal WaysIn(StoredAccount account, string[] links)
        {
            _stamp = account.SecurityStamp;
            _passwordHash = account.PasswordHash;
            Links = links;
        }

        internal bool HasPassword
        {
            get { return _passwordHash is not null; }
        }

        internal string[] Links { get; }

        /// <summary>Compares the rows, and prints neither a hash nor a stamp when they differ.</summary>
        internal void ShouldBeTheSameAs(WaysIn other)
        {
            other.Links.ShouldBe(expected: Links);
            string.Equals(a: other._passwordHash, b: _passwordHash, comparisonType: StringComparison.Ordinal)
                    .ShouldBeTrue(customMessage: "the password hash changed");
            string.Equals(a: other._stamp, b: _stamp, comparisonType: StringComparison.Ordinal)
                    .ShouldBeTrue(customMessage: "the security stamp changed");
        }

        private readonly string? _stamp;
        private readonly string? _passwordHash;
    }
}
