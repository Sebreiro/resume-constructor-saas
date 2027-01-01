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
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Google;

/// <summary>
/// Proofs of what a sign-up with Google does to an account that holds the address without a verified address,
/// on the real host with the Google stand-in. Anybody can sign up with a password for an address that is not
/// theirs; such an account never verifies the address. When the owner of the address signs up with Google, that
/// account is deleted whole and a new account with a new id is made, so the password of the one who made it in
/// advance and every verification link that was sent for it stop working. Nothing is deleted before the visitor
/// accepts the two documents.
/// </summary>
public sealed class UnverifiedReplacementTests
{
    /// <summary>
    /// After a password sign-up that was never verified, the sign-up with Google for the same address answers
    /// 204. The earlier account is gone, with its consents, its mail stamps and its queued e-mails. The account
    /// of the address has another id, a verified address, no password, two consents of its own and the link to
    /// the Google account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_UnverifiedAccountOfTheAddress_IsDeletedAndANewAccountIsMade()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient earlier = host.CreateClient();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await TestAccounts.SignUpAsync(client: earlier, email: Email);
        StoredAccount before = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();
        AccountConsent[] consentsBefore = await ReadAsync<AccountConsent>(host: host);
        AccountMailStamp[] stampsBefore = await ReadAsync<AccountMailStamp>(host: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);

        using HttpResponseMessage answer = await GoogleFlow.AcceptAsync(client: client);

        answer.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        before.EmailConfirmed.ShouldBeFalse();
        before.PasswordHash.ShouldNotBeNull();
        consentsBefore.Count(predicate: consent => consent.AccountId == before.Id).ShouldBe(expected: 2);
        stampsBefore.ShouldContain(elementPredicate: stamp => stamp.AccountId == before.Id);
        StoredAccount after = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();
        after.Id.ShouldNotBe(expected: before.Id);
        after.Email.ShouldBe(expected: Email);
        after.EmailConfirmed.ShouldBeTrue();
        after.PasswordHash.ShouldBeNull();
        AccountConsent[] consents = await ReadAsync<AccountConsent>(host: host);
        consents.Length.ShouldBe(expected: 2);
        consents.ShouldAllBe(elementPredicate: consent => consent.AccountId == after.Id);
        (await ReadAsync<AccountMailStamp>(host: host)).ShouldBeEmpty();
        (await ReadAsync<OutboxMessage>(host: host)).ShouldBeEmpty();
        IdentityUserLogin<Guid> link = (await ReadAsync<IdentityUserLogin<Guid>>(host: host)).ShouldHaveSingleItem();
        link.UserId.ShouldBe(expected: after.Id);
        link.ProviderKey.ShouldBe(expected: Subject);
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBe(expected: Email);
    }

    /// <summary>
    /// The one who made the account in advance gets nothing from it. After the sign-up with Google, a sign-in
    /// with the earlier password answers 401 with the code <c>InvalidCredentials</c>, the answer for a wrong
    /// address or password, and the verification link that was sent for the earlier account answers 400 with
    /// the code <c>LinkInvalid</c>. Neither request changes the account of the address or signs anybody in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostGoogleSignUp_UnverifiedAccountOfTheAddress_EarlierPasswordAndLinkStopWorking()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient earlier = host.CreateClient();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await TestAccounts.SignUpAsync(client: earlier, email: Email);
        MailLink.Target link = await ReadTheLinkAsync(host: host);
        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);
        using HttpResponseMessage accepted = await GoogleFlow.AcceptAsync(client: client);
        StoredAccount made = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();

        using HttpResponseMessage signIn = await earlier.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSignIn,
                value: new JsonObject { ["email"] = Email, ["password"] = TestAccounts.Password },
                cancellationToken: Token);
        using HttpResponseMessage verify = await earlier.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountVerifyEmail,
                value: new JsonObject { ["accountId"] = link.AccountIdText, ["token"] = link.Token },
                cancellationToken: Token);

        accepted.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        link.AccountId.ShouldNotBe(expected: made.Id);
        await ShouldBeProblemAsync(answer: signIn, statusCode: HttpStatusCode.Unauthorized, code: "InvalidCredentials");
        await ShouldBeProblemAsync(answer: verify, statusCode: HttpStatusCode.BadRequest, code: "LinkInvalid");
        GoogleFlow.SetCookieOf(response: signIn, name: GoogleFlow.SessionCookie).ShouldBeNull();
        (await GoogleFlow.SignedInEmailAsync(client: earlier)).ShouldBeNull();
        StoredAccount after = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();
        after.Id.ShouldBe(expected: made.Id);
        after.PasswordHash.ShouldBeNull();
        after.SecurityStamp.ShouldBe(expected: made.SecurityStamp);
    }

    /// <summary>
    /// Nothing is deleted until the visitor accepts the two documents. The callback of a sign-in at Google for
    /// the address of an account without a verified address sends the browser to the page that finishes a
    /// sign-up, and a question about the pending sign-up follows; after both the account is still there, with
    /// its id, its password and its consents, still without a verified address and without a link.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task Callback_UnverifiedAccountBeforeTheAcceptance_IsStillThere()
    {
        await using var host = new ResumeApiFactory();
        using HttpClient earlier = host.CreateClient();
        using HttpClient client = GoogleFlow.CreateClient(factory: host);
        await TestAccounts.SignUpAsync(client: earlier, email: Email);
        StoredAccount before = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();

        await GoogleFlow.ReachConsentPageAsync(client: client, email: Email, subject: Subject);
        using HttpResponseMessage pending = await client.GetAsync(
                requestUri: ApiRoutes.AccountGooglePendingSignUp,
                cancellationToken: Token);

        pending.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        StoredAccount after = (await ReadAsync<StoredAccount>(host: host)).ShouldHaveSingleItem();
        after.Id.ShouldBe(expected: before.Id);
        after.EmailConfirmed.ShouldBeFalse();
        after.PasswordHash.ShouldNotBeNull().ShouldBe(expected: before.PasswordHash);
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        AccountConsent[] consents = await ReadAsync<AccountConsent>(host: host);
        consents.Count(predicate: consent => consent.AccountId == before.Id).ShouldBe(expected: 2);
        (await ReadAsync<IdentityUserLogin<Guid>>(host: host)).ShouldBeEmpty();
        (await GoogleFlow.SignedInEmailAsync(client: client)).ShouldBeNull();
    }

    private const string Email = "ada.lovelace@example.test";
    private const string Subject = "google-subject-of-ada-000000000001";
    private const string ProblemMediaType = "application/problem+json";
    private const string CodeMember = "code";
    private const int MailWaitSeconds = 30;

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static async Task<MailLink.Target> ReadTheLinkAsync(ResumeApiFactory host)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(token: Token);
        bound.CancelAfter(delay: TimeSpan.FromSeconds(seconds: MailWaitSeconds));
        CaughtMail.Message mail = await CaughtMail.WaitForAsync(
                folder: host.MailFolder,
                recipient: Email,
                cancellationToken: bound.Token);
        return MailLink.Parse(body: mail.Body);
    }

    private static async Task ShouldBeProblemAsync(HttpResponseMessage answer, HttpStatusCode statusCode, string code)
    {
        answer.StatusCode.ShouldBe(expected: statusCode);
        answer.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe(expected: ProblemMediaType);
        JsonNode? body = await answer.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: Token);
        body.ShouldNotBeNull()[CodeMember].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: code);
    }

    private static async Task<TEntity[]> ReadAsync<TEntity>(ResumeApiFactory host)
            where TEntity : class
    {
        IDbContextFactory<ResumeDbContext> contexts =
                host.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<TEntity>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }
}
