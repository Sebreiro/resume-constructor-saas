using System;
using System.Buffers.Binary;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of the stored account of the tests: <see cref="TestAccounts.AddStoredAsync"/> puts one account row into
/// the database of its host without a request, and the product takes that row for an account.
/// </summary>
public sealed class StoredAccountTests
{
    /// <summary>
    /// On a new host the helper adds exactly one row to the table <c>account</c> and returns its id: a version 7
    /// Guid of the time of the host's clock. The row holds the address as given and in its upper-case normalized
    /// form, as e-mail address and as user name, an address that is not verified, no password hash, the language
    /// <c>en</c>, the time of the clock and a security stamp.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddStoredAsync_NewAddress_AddsOneAccountRowAndReturnsItsId()
    {
        await using ResumeApiFactory factory = CreateFactory();

        Guid id = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        StoredAccount[] accounts = await ReadAccountsAsync(factory: factory);

        StoredAccount account = accounts.ShouldHaveSingleItem();
        account.Id.ShouldBe(expected: id);
        account.Id.Version.ShouldBe(expected: 7);
        UnixMilliseconds(id: account.Id).ShouldBe(expected: _clockTime.ToUnixTimeMilliseconds());
        account.Email.ShouldBe(expected: Email);
        account.UserName.ShouldBe(expected: Email);
        account.NormalizedEmail.ShouldBe(expected: NormalizedEmail);
        account.NormalizedUserName.ShouldBe(expected: NormalizedEmail);
        account.EmailConfirmed.ShouldBeFalse();
        account.PasswordHash.ShouldBeNull();
        account.Language.ShouldBe(expected: "en");
        account.CreatedAt.ShouldBe(expected: _clockTime);
        account.SecurityStamp.ShouldNotBeNullOrWhiteSpace();
        account.LockoutEnabled.ShouldBeTrue();
    }

    /// <summary>
    /// Two calls for two addresses add two rows, each with the id its call returned, and the two ids differ
    /// although the clock did not move between the calls.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddStoredAsync_TwoAddresses_AddsTwoRowsWithDifferentIds()
    {
        await using ResumeApiFactory factory = CreateFactory();

        Guid firstId = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        Guid secondId = await TestAccounts.AddStoredAsync(factory: factory, email: OtherEmail);
        StoredAccount[] accounts = await ReadAccountsAsync(factory: factory);

        firstId.ShouldNotBe(expected: secondId);
        accounts.Length.ShouldBe(expected: 2);
        accounts.Single(predicate: account => account.Id == firstId).Email.ShouldBe(expected: Email);
        accounts.Single(predicate: account => account.Id == secondId).Email.ShouldBe(expected: OtherEmail);
    }

    /// <summary>
    /// A stored account counts as an account for the product: a sign-up through the route for its address,
    /// written in another letter case, answers 204 and stores no second account, and the stored row keeps its id
    /// and gets no password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task PostSignUp_AddressOfAStoredAccount_KeepsOneAccount()
    {
        await using ResumeApiFactory factory = CreateFactory();
        using HttpClient client = factory.CreateClient();
        Guid id = await TestAccounts.AddStoredAsync(factory: factory, email: Email);

        await TestAccounts.SignUpAsync(client: client, email: EmailInAnotherCase);
        StoredAccount[] accounts = await ReadAccountsAsync(factory: factory);

        StoredAccount account = accounts.ShouldHaveSingleItem();
        account.Id.ShouldBe(expected: id);
        account.Email.ShouldBe(expected: Email);
        account.PasswordHash.ShouldBeNull();
    }

    private const string Email = "Grace.Hopper@Example.test";
    private const string EmailInAnotherCase = "gRACE.hOPPER@eXAMPLE.TEST";
    private const string NormalizedEmail = "GRACE.HOPPER@EXAMPLE.TEST";
    private const string OtherEmail = "Alan.Turing@Example.test";

    private static readonly DateTimeOffset _clockTime = new(
            year: 2027,
            month: 6,
            day: 5,
            hour: 4,
            minute: 3,
            second: 2,
            millisecond: 109,
            offset: TimeSpan.Zero);

    private static ResumeApiFactory CreateFactory()
    {
        var clock = new TestClock(now: _clockTime);
        return new ResumeApiFactory(
                testServices: services => services.AddSingleton<TimeProvider>(implementationInstance: clock));
    }

    private static async Task<StoredAccount[]> ReadAccountsAsync(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        return await context.Set<StoredAccount>().AsNoTracking().ToArrayAsync(
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private static long UnixMilliseconds(Guid id)
    {
        ulong firstEightBytes = BinaryPrimitives.ReadUInt64BigEndian(source: id.ToByteArray(bigEndian: true));
        return (long)(firstEightBytes >> 16);
    }
}
