using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Persistence;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The ways a test gets an account. A test uses these helpers and not a port of the product, so it does not
/// depend on the shape of a port.
/// </summary>
internal static class TestAccounts
{
    /// <summary>The password of every account a test signs up: 20 characters of every character class.</summary>
    internal const string Password = "Test-Password-No-001";

    /// <summary>The language of every account a test makes.</summary>
    internal const string Language = "en";

    /// <summary>The version name of the terms of service that a sign-up of a test carries.</summary>
    internal const string DocumentVersion = "2026-12-draft";

    /// <summary>
    /// The version name of the privacy policy that a sign-up of a test carries. It is newer than
    /// <see cref="DocumentVersion"/>: the privacy policy changed when Google sign-in arrived, with the library, with
    /// the further sections of the library and with the resumes, and the terms of service did not.
    /// </summary>
    internal const string PrivacyVersion = "2027-01-draft-3";

    /// <summary>
    /// Makes the body of a sign-up that the product accepts: the given address, <see cref="Password"/>, the
    /// acceptance of both documents with <see cref="DocumentVersion"/> for the terms of service and
    /// <see cref="PrivacyVersion"/> for the privacy policy, and <see cref="Language"/>.
    /// </summary>
    /// <param name="email">The e-mail address of the new account.</param>
    /// <returns>The body of the sign-up request.</returns>
    internal static SignUpRequestDto ValidSignUp(string email)
    {
        return new SignUpRequestDto(
                email: email,
                password: Password,
                acceptsDocuments: true,
                termsVersion: DocumentVersion,
                privacyVersion: PrivacyVersion,
                language: Language);
    }

    /// <summary>
    /// Signs an account up through the sign-up route, with the body of <see cref="ValidSignUp"/>, and expects the
    /// answer 204.
    /// </summary>
    /// <param name="client">A client of the host under test.</param>
    /// <param name="email">The e-mail address of the new account.</param>
    /// <returns>A task that completes when the route has answered 204.</returns>
    internal static async Task SignUpAsync(HttpClient client, string email)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSignUp,
                value: ValidSignUp(email: email),
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// Makes an account whose address is verified, the way a user gets one: it signs the account up through the
    /// sign-up route with <see cref="SignUpAsync"/>, and then, in one scope of the services of the host, finds
    /// the account by its address, makes a verification token through the account port and uses the token
    /// through the link port, as the verification link does. The password of the account is
    /// <see cref="Password"/>. The helper signs nobody in.
    /// </summary>
    /// <param name="factory">
    /// The host under test: the factory itself, or a host derived from it with settings of its own. The client
    /// has to be a client of the same host.
    /// </param>
    /// <param name="client">A client of the host under test.</param>
    /// <param name="email">The e-mail address of the new account.</param>
    /// <returns>A task whose result is the id of the account.</returns>
    internal static async Task<Guid> CreateVerifiedAsync(
            WebApplicationFactory<Program> factory,
            HttpClient client,
            string email)
    {
        await SignUpAsync(client: client, email: email);
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore accounts = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        IAccountLinkStore links = scope.ServiceProvider.GetRequiredService<IAccountLinkStore>();
        AccountDto? account = await accounts.FindByEmailAsync(
                email: email,
                cancellationToken: TestContext.Current.CancellationToken);
        account.ShouldNotBeNull();
        string? token = await accounts.CreateEmailVerificationTokenAsync(
                accountId: account.Id,
                cancellationToken: TestContext.Current.CancellationToken);
        LinkOutcome outcome = await links.ConfirmEmailAsync(
                accountId: account.Id,
                token: token.ShouldNotBeNull(),
                cancellationToken: TestContext.Current.CancellationToken);
        outcome.ShouldBe(expected: LinkOutcome.Done);
        return account.Id;
    }

    /// <summary>
    /// Signs in through the sign-in route with the given address and <see cref="Password"/>, and expects the
    /// answer 204. A client of the factory keeps cookies, so its later calls carry the session cookie of the
    /// answer.
    /// </summary>
    /// <param name="client">A client of the host under test, which keeps cookies.</param>
    /// <param name="email">The e-mail address of an account whose address is verified.</param>
    /// <returns>A task that completes when the route has answered 204.</returns>
    internal static async Task SignInAsync(HttpClient client, string email)
    {
        using HttpResponseMessage response = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSignIn,
                value: new SignInRequestDto(email: email, password: Password),
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
    }

    /// <summary>
    /// Reads the security stamp an account has now, through the sign-in port. A change of a way in is asked for
    /// with the stamp of a session, so a test that makes such a change through the login port gives this one.
    /// </summary>
    /// <param name="factory">The host under test: the factory itself, or a host derived from it.</param>
    /// <param name="accountId">The id of the account.</param>
    /// <returns>A task whose result is the stamp, or an empty text when no account has the id.</returns>
    internal static async Task<string> SecurityStampOfAsync(WebApplicationFactory<Program> factory, Guid accountId)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountSignInStore store = scope.ServiceProvider.GetRequiredService<IAccountSignInStore>();
        string? stamp = await store.GetSecurityStampAsync(
                accountId: accountId,
                cancellationToken: TestContext.Current.CancellationToken);
        return stamp ?? string.Empty;
    }

    /// <summary>
    /// Puts one account into the database of the host of the factory, without a request: one row of the table
    /// <c>account</c>, added through an EF Core context of the host. The row is what the product stores for a new
    /// account, without a password: an id that is a version 7 Guid of the host's clock, the address as user name
    /// and e-mail address with the normalized forms of Identity's normalizer, <see cref="Language"/>, the time of
    /// the clock, a new security stamp, an address that is not verified and no password hash. The helper calls no
    /// route, no port and no use case, and it writes no other row, so a test that asserts on stored rows decides
    /// alone what its host stores. A test that needs more for such an account, such as a verified address or a
    /// password, uses a helper of its own.
    /// </summary>
    /// <param name="factory">The factory of the host under test.</param>
    /// <param name="email">The e-mail address of the account.</param>
    /// <returns>A task whose result is the id of the stored account.</returns>
    internal static async Task<Guid> AddStoredAsync(ResumeApiFactory factory, string email)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        ILookupNormalizer normalizer = scope.ServiceProvider.GetRequiredService<ILookupNormalizer>();
        DateTimeOffset now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
        var account = new StoredAccount(
                id: Guid.CreateVersion7(timestamp: now),
                email: email,
                language: Language,
                createdAt: now)
        {
            NormalizedUserName = normalizer.NormalizeName(name: email),
            NormalizedEmail = normalizer.NormalizeEmail(email: email),
            SecurityStamp = Guid.NewGuid().ToString(),
            LockoutEnabled = true,
        };

        IDbContextFactory<ResumeDbContext> contexts =
                scope.ServiceProvider.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        context.Add(entity: account);
        await context.SaveChangesAsync(cancellationToken: TestContext.Current.CancellationToken);
        return account.Id;
    }
}
