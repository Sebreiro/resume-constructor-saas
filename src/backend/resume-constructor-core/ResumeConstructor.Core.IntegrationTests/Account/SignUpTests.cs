using System;
using System.Buffers.Binary;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.API.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of the sign-up route on the real host: a request passes the HTTP layer, the application layer and the
/// account port of the data access layer, and its account is stored in the table <c>account</c> of the host's
/// own database file, with a hash in place of the password; one address has one account, in any letter case;
/// and the account's acceptance of the two legal documents is stored with the versions the request carried.
/// </summary>
public sealed class SignUpTests
{
    /// <summary>
    /// A sign-up for a new address answers 204 and stores one account: the address without the blanks around it,
    /// its upper-case normalized form, a password hash and nowhere the password, an address that is not
    /// verified, the language of the request, the time of the host's clock, and an id that is a version 7 Guid
    /// of that time.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_NewAddress_StoresOneAccountWithAHashedPassword()
    {
        await using ResumeApiFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await PostSignUpAsync(client: client, email: $"  {Email} ");
        StoredAccount[] accounts = await ReadAccountsAsync(factory: factory);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        StoredAccount account = accounts.ShouldHaveSingleItem();
        account.Email.ShouldBe(expected: Email);
        account.NormalizedEmail.ShouldBe(expected: NormalizedEmail);
        account.EmailConfirmed.ShouldBeFalse();
        account.Language.ShouldBe(expected: TestAccounts.Language);
        account.CreatedAt.ShouldBe(expected: _clockTime);
        account.Id.Version.ShouldBe(expected: 7);
        UnixMilliseconds(id: account.Id).ShouldBe(expected: _clockTime.ToUnixTimeMilliseconds());
        ShouldHoldAHashAndNotThePassword(account: account);
    }

    /// <summary>
    /// A second sign-up for the address of an account, written in another letter case, answers 204 like the
    /// first and stores no second account: the table still holds the one account of the first sign-up.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_SameAddressInAnotherCase_KeepsOneAccount()
    {
        await using ResumeApiFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: Email);

        using HttpResponseMessage response = await PostSignUpAsync(client: client, email: EmailInAnotherCase);
        StoredAccount[] accounts = await ReadAccountsAsync(factory: factory);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        accounts.ShouldHaveSingleItem().Email.ShouldBe(expected: Email);
    }

    /// <summary>
    /// A sign-up stores one consent row per legal document for the new account: the terms of service with the
    /// terms version of the request body and the privacy policy with its privacy version, each accepted at the
    /// time of the host's clock. The host of the test names the same two versions as its current ones.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_NewAddress_StoresTheVersionsOfTheRequest()
    {
        await using ResumeApiFactory shared = CreateFactory();
        await using WebApplicationFactory<Program> factory = shared.WithWebHostBuilder(
                configuration: UseOwnDocumentVersions);
        using HttpClient client = factory.CreateClient();
        var body = new SignUpRequestDto(
                email: Email,
                password: TestAccounts.Password,
                acceptsDocuments: true,
                termsVersion: TermsVersion,
                privacyVersion: PrivacyVersion,
                language: TestAccounts.Language);

        using HttpResponseMessage response = await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSignUp,
                value: body,
                cancellationToken: TestContext.Current.CancellationToken);
        StoredAccount[] accounts = await ReadAsync<StoredAccount>(services: factory.Services);
        AccountConsent[] consents = await ReadAsync<AccountConsent>(services: factory.Services);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.NoContent);
        StoredAccount account = accounts.ShouldHaveSingleItem();
        consents.Length.ShouldBe(expected: 2);
        ShouldBeConsent(consents: consents, accountId: account.Id, kind: DocumentKind.Terms, version: TermsVersion);
        ShouldBeConsent(
                consents: consents,
                accountId: account.Id,
                kind: DocumentKind.Privacy,
                version: PrivacyVersion);
    }

    private const string Email = "Ada.Lovelace@Example.test";
    private const string EmailInAnotherCase = "aDA.lOVELACE@eXAMPLE.TEST";
    private const string NormalizedEmail = "ADA.LOVELACE@EXAMPLE.TEST";
    private const string TermsVersion = "terms-of-the-test";
    private const string PrivacyVersion = "privacy-of-the-test";

    private static readonly DateTimeOffset _clockTime = new(
            year: 2027,
            month: 2,
            day: 3,
            hour: 4,
            minute: 5,
            second: 6,
            millisecond: 789,
            offset: TimeSpan.Zero);

    private static ResumeApiFactory CreateFactory()
    {
        var clock = new TestClock(now: _clockTime);
        return new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
    }

    private static async Task<HttpResponseMessage> PostSignUpAsync(HttpClient client, string email)
    {
        return await client.PostAsJsonAsync(
                requestUri: ApiRoutes.AccountSignUp,
                value: TestAccounts.ValidSignUp(email: email),
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private static void UseOwnDocumentVersions(IWebHostBuilder builder)
    {
        builder.UseSetting(key: "Documents:TermsVersion", value: TermsVersion);
        builder.UseSetting(key: "Documents:PrivacyVersion", value: PrivacyVersion);
    }

    private static async Task<StoredAccount[]> ReadAccountsAsync(ResumeApiFactory factory)
    {
        return await ReadAsync<StoredAccount>(services: factory.Services);
    }

    private static async Task<TEntity[]> ReadAsync<TEntity>(IServiceProvider services)
            where TEntity : class
    {
        IDbContextFactory<ResumeDbContext> contexts =
                services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        return await context.Set<TEntity>().AsNoTracking().ToArrayAsync(
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private static void ShouldBeConsent(AccountConsent[] consents, Guid accountId, DocumentKind kind, string version)
    {
        AccountConsent consent = consents.Single(predicate: row => row.Kind == kind);
        consent.AccountId.ShouldBe(expected: accountId);
        consent.Version.ShouldBe(expected: version);
        consent.AcceptedAt.ShouldBe(expected: _clockTime);
    }

    private static void ShouldHoldAHashAndNotThePassword(StoredAccount account)
    {
        account.PasswordHash.ShouldNotBeNullOrWhiteSpace();
        string?[] texts =
        [
            account.PasswordHash,
            account.UserName,
            account.NormalizedUserName,
            account.Email,
            account.NormalizedEmail,
            account.SecurityStamp,
            account.ConcurrencyStamp,
            account.Language,
        ];
        foreach (string? text in texts)
        {
            text.ShouldNotBeNull();
            text.ShouldNotContain(expected: TestAccounts.Password, caseSensitivity: Case.Insensitive);
        }
    }

    private static long UnixMilliseconds(Guid id)
    {
        ulong firstEightBytes = BinaryPrimitives.ReadUInt64BigEndian(source: id.ToByteArray(bigEndian: true));
        return (long)(firstEightBytes >> 16);
    }
}
