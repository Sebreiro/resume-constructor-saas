using System;
using System.Buffers.Binary;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs at the sign-in port of the data access layer, on the real host: a test opens a scope on the services
/// of its host, as a request does, and asks the port. An account of these tests is signed up through the route
/// and its address is verified by setting the stored flag, so the tests do not need a link. The hosts keep the
/// system clock, because Identity counts the time an account stays locked on the system clock: the one test that
/// lets that time pass sets it to one second on its own host and waits in real time.
/// </summary>
public sealed class AccountSignInStoreTests
{
    /// <summary>
    /// The right password of an account with a verified address is accepted, and the answer holds the id and the
    /// stored security stamp of the account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CheckPasswordAsync_VerifiedAccountRightPassword_IsAcceptedWithIdAndStamp()
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount account = await AddAccountAsync(factory: factory, email: Email);

        PasswordCheckResultDto result = await CheckAsync(
                factory: factory,
                email: Email,
                password: TestAccounts.Password);

        result.Outcome.ShouldBe(expected: PasswordCheckOutcome.Accepted);
        result.AccountId.ShouldBe(expected: account.Id);
        account.SecurityStamp.ShouldNotBeNullOrWhiteSpace();
        result.SecurityStamp.ShouldBe(expected: account.SecurityStamp);
    }

    /// <summary>
    /// The address is found in another letter case and with blanks around it: the right password is accepted for
    /// the same account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CheckPasswordAsync_AddressInAnotherLetterCase_IsAccepted()
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount account = await AddAccountAsync(factory: factory, email: Email);

        PasswordCheckResultDto result = await CheckAsync(
                factory: factory,
                email: $"  {EmailInAnotherCase} ",
                password: TestAccounts.Password);

        result.Outcome.ShouldBe(expected: PasswordCheckOutcome.Accepted);
        result.AccountId.ShouldBe(expected: account.Id);
    }

    /// <summary>
    /// A wrong password for an account with a verified address is rejected, and the answer holds no id and no
    /// security stamp.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CheckPasswordAsync_WrongPassword_IsRejectedWithoutIdOrStamp()
    {
        await using ResumeApiFactory factory = CreateFactory();
        _ = await AddAccountAsync(factory: factory, email: Email);

        PasswordCheckResultDto result = await CheckAsync(factory: factory, email: Email, password: WrongPassword);

        ShouldHoldNoAccount(result: result, outcome: PasswordCheckOutcome.Rejected);
    }

    /// <summary>
    /// An address that has no account is answered like a wrong password: the two answers are equal in every
    /// member, and the answer type has no member beside the three that are compared. Each of the two calls costs
    /// exactly one check of a password by the hasher of the host, so the time of an answer does not tell the two
    /// apart either.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CheckPasswordAsync_UnknownAddress_IsRejectedLikeAWrongPassword()
    {
        var probe = new HasherProbe();
        await using ResumeApiFactory factory = CreateFactory(probe: probe);
        _ = await AddAccountAsync(factory: factory, email: Email);
        int checksAtStart = probe.Verifications;

        PasswordCheckResultDto wrong = await CheckAsync(factory: factory, email: Email, password: WrongPassword);
        int checksAfterWrong = probe.Verifications;
        PasswordCheckResultDto unknown = await CheckAsync(
                factory: factory,
                email: OtherEmail,
                password: WrongPassword);
        int checksAfterUnknown = probe.Verifications;

        ShouldHoldNoAccount(result: wrong, outcome: PasswordCheckOutcome.Rejected);
        unknown.Outcome.ShouldBe(expected: wrong.Outcome);
        unknown.AccountId.ShouldBe(expected: wrong.AccountId);
        unknown.SecurityStamp.ShouldBe(expected: wrong.SecurityStamp);
        typeof(PasswordCheckResultDto).GetProperties().Select(selector: property => property.Name).ShouldBe(
                expected: ["Outcome", "AccountId", "SecurityStamp"],
                ignoreOrder: true);
        (checksAfterWrong - checksAtStart).ShouldBe(expected: 1);
        (checksAfterUnknown - checksAfterWrong).ShouldBe(expected: 1);
    }

    /// <summary>
    /// The right password of an account whose address is not verified is answered "not verified", with no id and
    /// no security stamp.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CheckPasswordAsync_UnverifiedAccountRightPassword_IsNotVerified()
    {
        await using ResumeApiFactory factory = CreateFactory();
        _ = await AddAccountAsync(factory: factory, email: Email, verified: false);

        PasswordCheckResultDto result = await CheckAsync(
                factory: factory,
                email: Email,
                password: TestAccounts.Password);

        ShouldHoldNoAccount(result: result, outcome: PasswordCheckOutcome.NotVerified);
    }

    /// <summary>
    /// A wrong password of an account whose address is not verified is rejected like any wrong password: "not
    /// verified" is given only after the right password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CheckPasswordAsync_UnverifiedAccountWrongPassword_IsRejected()
    {
        await using ResumeApiFactory factory = CreateFactory();
        _ = await AddAccountAsync(factory: factory, email: Email, verified: false);

        PasswordCheckResultDto result = await CheckAsync(factory: factory, email: Email, password: WrongPassword);

        ShouldHoldNoAccount(result: result, outcome: PasswordCheckOutcome.Rejected);
    }

    /// <summary>
    /// Five wrong passwords in a row, each of them rejected, lock the account: the stored end of the lock is
    /// then later than the system clock and not later than the lockout time of the host from now, and the sixth
    /// call, with the right password, is rejected with no id and no security stamp.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CheckPasswordAsync_FiveWrongPasswords_LockTheAccount()
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount account = await AddAccountAsync(factory: factory, email: Email);
        TimeSpan lockoutTime = factory.Services.GetRequiredService<IOptions<IdentityOptions>>()
                .Value.Lockout.DefaultLockoutTimeSpan;

        PasswordCheckOutcome[] wrong = await CheckTimesAsync(
                factory: factory,
                password: WrongPassword,
                times: FailuresThatLock);
        PasswordCheckResultDto locked = await CheckAsync(
                factory: factory,
                email: Email,
                password: TestAccounts.Password);
        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        StoredAccount stored = await ReadAccountAsync(factory: factory, accountId: account.Id);

        wrong.ShouldBe(expected: Rejections(count: FailuresThatLock));
        ShouldHoldNoAccount(result: locked, outcome: PasswordCheckOutcome.Rejected);
        DateTimeOffset lockoutEnd = stored.LockoutEnd.ShouldNotBeNull();
        lockoutEnd.ShouldBeGreaterThan(expected: now);
        lockoutEnd.ShouldBeLessThanOrEqualTo(expected: now + lockoutTime);
    }

    /// <summary>
    /// A locked account is answered like an address without an account, whatever the password is. The right
    /// password and a wrong one are both rejected, with no id and no security stamp. Each of the two calls costs
    /// exactly one check of a password by the hasher of the host, as a call for an address without an account
    /// does, and neither call changes the stored count of wrong passwords or the stored end of the lock.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CheckPasswordAsync_LockedAccount_IsRejectedLikeAnUnknownAddress()
    {
        var probe = new HasherProbe();
        await using ResumeApiFactory factory = CreateFactory(probe: probe);
        StoredAccount account = await AddAccountAsync(factory: factory, email: Email);
        _ = await CheckTimesAsync(factory: factory, password: WrongPassword, times: FailuresThatLock);
        StoredAccount locked = await ReadAccountAsync(factory: factory, accountId: account.Id);
        int checksAtStart = probe.Verifications;

        PasswordCheckResultDto right = await CheckAsync(
                factory: factory,
                email: Email,
                password: TestAccounts.Password);
        int checksAfterRight = probe.Verifications;
        PasswordCheckResultDto wrong = await CheckAsync(factory: factory, email: Email, password: WrongPassword);
        int checksAfterWrong = probe.Verifications;
        PasswordCheckResultDto unknown = await CheckAsync(
                factory: factory,
                email: OtherEmail,
                password: TestAccounts.Password);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: account.Id);

        locked.LockoutEnd.ShouldNotBeNull();
        foreach (PasswordCheckResultDto result in new[] { right, wrong })
        {
            result.Outcome.ShouldBe(expected: unknown.Outcome);
            result.AccountId.ShouldBeNull();
            result.SecurityStamp.ShouldBeNull();
        }

        unknown.Outcome.ShouldBe(expected: PasswordCheckOutcome.Rejected);
        (checksAfterRight - checksAtStart).ShouldBe(expected: 1);
        (checksAfterWrong - checksAfterRight).ShouldBe(expected: 1);
        (probe.Verifications - checksAfterWrong).ShouldBe(expected: 1);
        after.LockoutEnd.ShouldBe(expected: locked.LockoutEnd);
        after.AccessFailedCount.ShouldBe(expected: locked.AccessFailedCount);
    }

    /// <summary>
    /// After the lockout time the right password is accepted again. The host of the test locks an account for
    /// one second. Five wrong passwords lock the account, which the stored end of the lock shows; the test then
    /// waits in real time for longer than that second, because Identity counts the lock on the system clock.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CheckPasswordAsync_AfterTheLockoutTime_AcceptsTheRightPasswordAgain()
    {
        await using ResumeApiFactory shared = CreateFactory();
        await using WebApplicationFactory<Program> factory = shared.WithWebHostBuilder(
                configuration: builder => builder.UseSetting(key: "Account:LockoutDuration", value: "00:00:01"));
        StoredAccount account = await AddAccountAsync(factory: factory, email: Email);

        PasswordCheckOutcome[] wrong = await CheckTimesAsync(
                factory: factory,
                password: WrongPassword,
                times: FailuresThatLock);
        StoredAccount locked = await ReadAccountAsync(factory: factory, accountId: account.Id);
        await Task.Delay(delay: _longerThanTheShortLockout, cancellationToken: Token);
        PasswordCheckResultDto result = await CheckAsync(
                factory: factory,
                email: Email,
                password: TestAccounts.Password);

        wrong.ShouldBe(expected: Rejections(count: FailuresThatLock));
        account.LockoutEnd.ShouldBeNull();
        locked.LockoutEnd.ShouldNotBeNull();
        result.Outcome.ShouldBe(expected: PasswordCheckOutcome.Accepted);
        result.AccountId.ShouldBe(expected: account.Id);
    }

    /// <summary>
    /// The right password clears the count of wrong ones: after four wrong passwords and the right one, four
    /// more wrong passwords do not lock the account, and the right password is accepted once more.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CheckPasswordAsync_RightPasswordAfterFourWrong_ClearsTheCount()
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount account = await AddAccountAsync(factory: factory, email: Email);

        PasswordCheckOutcome[] firstWrong = await CheckTimesAsync(
                factory: factory,
                password: WrongPassword,
                times: FailuresThatLock - 1);
        StoredAccount counted = await ReadAccountAsync(factory: factory, accountId: account.Id);
        PasswordCheckResultDto right = await CheckAsync(
                factory: factory,
                email: Email,
                password: TestAccounts.Password);
        StoredAccount cleared = await ReadAccountAsync(factory: factory, accountId: account.Id);
        PasswordCheckOutcome[] moreWrong = await CheckTimesAsync(
                factory: factory,
                password: WrongPassword,
                times: FailuresThatLock - 1);
        PasswordCheckResultDto rightAgain = await CheckAsync(
                factory: factory,
                email: Email,
                password: TestAccounts.Password);

        firstWrong.ShouldBe(expected: Rejections(count: FailuresThatLock - 1));
        counted.AccessFailedCount.ShouldBe(expected: FailuresThatLock - 1);
        right.Outcome.ShouldBe(expected: PasswordCheckOutcome.Accepted);
        cleared.AccessFailedCount.ShouldBe(expected: 0);
        moreWrong.ShouldBe(expected: Rejections(count: FailuresThatLock - 1));
        rightAgain.Outcome.ShouldBe(expected: PasswordCheckOutcome.Accepted);
    }

    /// <summary>
    /// A hash made with fewer iterations than the host asks for is replaced after a check that accepted the
    /// password. The account is made on a host with 1000 iterations and checked on a second host on the same
    /// database with 2000: afterwards the stored hash holds 2000. The security stamp of the account stays, so no
    /// session of the account ends because its hash was made again, and the first host still accepts the
    /// password and leaves the stronger hash as it is.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CheckPasswordAsync_HashWithFewerIterations_IsReplaced()
    {
        await using ResumeApiFactory first = CreateFactory();
        StoredAccount before = await AddAccountAsync(factory: first, email: Email);
        await using WebApplicationFactory<Program> second = OnTheSameDatabase(
                shared: first,
                key: "Account:PasswordHashIterations",
                value: "2000");

        PasswordCheckResultDto result = await CheckAsync(
                factory: second,
                email: Email,
                password: TestAccounts.Password);
        StoredAccount after = await ReadAccountAsync(factory: second, accountId: before.Id);
        PasswordCheckResultDto onFirst = await CheckAsync(
                factory: first,
                email: Email,
                password: TestAccounts.Password);
        StoredAccount afterFirst = await ReadAccountAsync(factory: first, accountId: before.Id);

        Iterations(passwordHash: before.PasswordHash).ShouldBe(expected: 1000u);
        result.Outcome.ShouldBe(expected: PasswordCheckOutcome.Accepted);
        result.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        Iterations(passwordHash: after.PasswordHash).ShouldBe(expected: 2000u);
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        onFirst.Outcome.ShouldBe(expected: PasswordCheckOutcome.Accepted);
        afterFirst.PasswordHash.ShouldBe(expected: after.PasswordHash);
    }

    /// <summary>
    /// The port tells the stored security stamp of an account, and nothing for an id that has no account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSecurityStampAsync_KnownAndUnknownAccount_ReturnsTheStampOrNull()
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount account = await AddAccountAsync(factory: factory, email: Email);

        string? known = await GetStampAsync(factory: factory, accountId: account.Id);
        string? unknown = await GetStampAsync(factory: factory, accountId: Guid.NewGuid());

        account.SecurityStamp.ShouldNotBeNullOrWhiteSpace();
        known.ShouldBe(expected: account.SecurityStamp);
        unknown.ShouldBeNull();
    }

    /// <summary>
    /// An account that has no password is answered like a wrong password, whatever password is given: the call
    /// costs one check of a password by the hasher of the host and counts as one wrong password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CheckPasswordAsync_AccountWithoutAPassword_IsRejected()
    {
        var probe = new HasherProbe();
        await using ResumeApiFactory factory = CreateFactory(probe: probe);
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: Email);

        PasswordCheckResultDto result = await CheckAsync(
                factory: factory,
                email: Email,
                password: TestAccounts.Password);
        StoredAccount stored = await ReadAccountAsync(factory: factory, accountId: accountId);

        ShouldHoldNoAccount(result: result, outcome: PasswordCheckOutcome.Rejected);
        stored.PasswordHash.ShouldBeNull();
        probe.Verifications.ShouldBe(expected: 1);
        stored.AccessFailedCount.ShouldBe(expected: 1);
    }

    /// <summary>
    /// Five wrong passwords at the same moment count as five: every one of them is rejected and the account is
    /// locked afterwards, so guesses sent together are not counted as one. A stand-in around the hasher of the
    /// host holds each call until all five check their password, so all five have read the account before any
    /// of them counts its failure.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CheckPasswordAsync_FiveWrongPasswordsAtOnce_LockTheAccount()
    {
        using var allCheck = new Barrier(participantCount: FailuresThatLock);
        var probe = new HasherProbe(gate: allCheck);
        await using ResumeApiFactory factory = CreateFactory(probe: probe);
        StoredAccount account = await AddAccountAsync(factory: factory, email: Email);

        PasswordCheckResultDto[] wrong = await Task.WhenAll(
                tasks: Enumerable.Range(start: 0, count: FailuresThatLock).Select(
                        selector: _ => Task.Run(
                                function: () => CheckAsync(factory: factory, email: Email, password: WrongPassword),
                                cancellationToken: Token)));
        StoredAccount stored = await ReadAccountAsync(factory: factory, accountId: account.Id);
        PasswordCheckResultDto locked = await CheckAsync(
                factory: factory,
                email: Email,
                password: TestAccounts.Password);

        wrong.Select(selector: result => result.Outcome).ShouldBe(expected: Rejections(count: FailuresThatLock));
        stored.LockoutEnd.ShouldNotBeNull().ShouldBeGreaterThan(expected: TimeProvider.System.GetUtcNow());
        locked.Outcome.ShouldBe(expected: PasswordCheckOutcome.Rejected);
    }

    private const string Email = "Ada.Lovelace@Example.test";
    private const string EmailInAnotherCase = "aDA.lOVELACE@eXAMPLE.TEST";
    private const string OtherEmail = "Alan.Turing@Example.test";
    private const string WrongPassword = "Wrong-Password-No-002";
    private const string DatabasePathKey = "Database:Path";
    private const int FailuresThatLock = 5;
    private const int IterationsOffset = 5;

    private static readonly TimeSpan _longerThanTheShortLockout = TimeSpan.FromMilliseconds(milliseconds: 1500);

    private static readonly TimeSpan _gateTimeout = TimeSpan.FromSeconds(seconds: 10);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static ResumeApiFactory CreateFactory(HasherProbe? probe = null)
    {
        if (probe is null)
        {
            return new ResumeApiFactory();
        }

        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton(implementationInstance: probe);
            services.AddScoped<PasswordHasher<StoredAccount>>();
            services.AddScoped<IPasswordHasher<StoredAccount>, ProbedPasswordHasher>();
        });
    }

    private static WebApplicationFactory<Program> OnTheSameDatabase(ResumeApiFactory shared, string key, string value)
    {
        string? databasePath = shared.Services.GetRequiredService<IConfiguration>()[DatabasePathKey];
        return shared.WithWebHostBuilder(configuration: builder =>
        {
            builder.UseSetting(key: DatabasePathKey, value: databasePath);
            builder.UseSetting(key: key, value: value);
        });
    }

    private static PasswordCheckOutcome[] Rejections(int count)
    {
        return [.. Enumerable.Repeat(element: PasswordCheckOutcome.Rejected, count: count)];
    }

    private static uint Iterations(string? passwordHash)
    {
        passwordHash.ShouldNotBeNull();
        byte[] bytes = Convert.FromBase64String(s: passwordHash);
        return BinaryPrimitives.ReadUInt32BigEndian(
                source: bytes.AsSpan(start: IterationsOffset, length: sizeof(uint)));
    }

    private static bool HasAddress(StoredAccount account, string email)
    {
        return string.Equals(a: account.Email, b: email, comparisonType: StringComparison.Ordinal);
    }

    private static void ShouldHoldNoAccount(PasswordCheckResultDto result, PasswordCheckOutcome outcome)
    {
        result.Outcome.ShouldBe(expected: outcome);
        result.AccountId.ShouldBeNull();
        result.SecurityStamp.ShouldBeNull();
    }

    private static async Task<StoredAccount> AddAccountAsync(
            WebApplicationFactory<Program> factory,
            string email,
            bool verified = true)
    {
        using HttpClient client = factory.CreateClient();
        await TestAccounts.SignUpAsync(client: client, email: email);
        StoredAccount[] accounts = await ReadAccountsAsync(factory: factory);
        Guid accountId = accounts.Single(predicate: account => HasAddress(account: account, email: email)).Id;
        if (verified)
        {
            await MarkVerifiedAsync(factory: factory, accountId: accountId);
        }

        return await ReadAccountAsync(factory: factory, accountId: accountId);
    }

    private static async Task<PasswordCheckResultDto> CheckAsync(
            WebApplicationFactory<Program> factory,
            string email,
            string password)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountSignInStore store = scope.ServiceProvider.GetRequiredService<IAccountSignInStore>();
        return await store.CheckPasswordAsync(email: email, password: password, cancellationToken: Token);
    }

    private static async Task<PasswordCheckOutcome[]> CheckTimesAsync(
            WebApplicationFactory<Program> factory,
            string password,
            int times)
    {
        var outcomes = new PasswordCheckOutcome[times];
        for (int index = 0; index < times; index++)
        {
            PasswordCheckResultDto result = await CheckAsync(factory: factory, email: Email, password: password);
            outcomes[index] = result.Outcome;
        }

        return outcomes;
    }

    private static async Task<string?> GetStampAsync(WebApplicationFactory<Program> factory, Guid accountId)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountSignInStore store = scope.ServiceProvider.GetRequiredService<IAccountSignInStore>();
        return await store.GetSecurityStampAsync(accountId: accountId, cancellationToken: Token);
    }

    private static async Task MarkVerifiedAsync(WebApplicationFactory<Program> factory, Guid accountId)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        int changed = await context.Set<StoredAccount>()
                .Where(predicate: account => account.Id == accountId)
                .ExecuteUpdateAsync(
                        setPropertyCalls: setters => setters.SetProperty(
                                propertyExpression: account => account.EmailConfirmed,
                                valueExpression: true),
                        cancellationToken: Token);
        changed.ShouldBe(expected: 1);
    }

    private static async Task<StoredAccount> ReadAccountAsync(WebApplicationFactory<Program> factory, Guid accountId)
    {
        StoredAccount[] accounts = await ReadAccountsAsync(factory: factory);
        return accounts.Single(predicate: account => account.Id == accountId);
    }

    private static async Task<StoredAccount[]> ReadAccountsAsync(WebApplicationFactory<Program> factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<StoredAccount>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }

    /// <summary>
    /// What a test learns from the hasher of its host: how often a password was checked. With a gate, a check
    /// also waits until every participant of the gate checks a password, or until the time-out.
    /// </summary>
    private sealed class HasherProbe
    {
        /// <summary>Initializes a new instance of the <see cref="HasherProbe"/> class.</summary>
        /// <param name="gate">The gate that opens when every participant has arrived, or none.</param>
        internal HasherProbe(Barrier? gate = null)
        {
            _gate = gate;
        }

        /// <summary>Gets how often the hasher of the host has checked a password.</summary>
        internal int Verifications
        {
            get { return Volatile.Read(location: ref _verifications); }
        }

        /// <summary>Notes one check of a password, and waits at the gate when there is one.</summary>
        internal void NoteVerification()
        {
            _ = Interlocked.Increment(location: ref _verifications);
            _ = _gate?.SignalAndWait(timeout: _gateTimeout);
        }

        private readonly Barrier? _gate;
        private int _verifications;
    }

    /// <summary>The registered password hasher, which tells the probe of the test about every check.</summary>
    private sealed class ProbedPasswordHasher : IPasswordHasher<StoredAccount>
    {
        /// <summary>Initializes a new instance of the <see cref="ProbedPasswordHasher"/> class.</summary>
        /// <param name="inner">The hasher of the product.</param>
        /// <param name="probe">The probe of the test.</param>
        public ProbedPasswordHasher(PasswordHasher<StoredAccount> inner, HasherProbe probe)
        {
            _inner = inner;
            _probe = probe;
        }

        /// <inheritdoc />
        public string HashPassword(StoredAccount user, string password)
        {
            return _inner.HashPassword(user: user, password: password);
        }

        /// <inheritdoc />
        public PasswordVerificationResult VerifyHashedPassword(
                StoredAccount user,
                string hashedPassword,
                string providedPassword)
        {
            _probe.NoteVerification();
            return _inner.VerifyHashedPassword(
                    user: user,
                    hashedPassword: hashedPassword,
                    providedPassword: providedPassword);
        }

        private readonly PasswordHasher<StoredAccount> _inner;
        private readonly HasherProbe _probe;
    }
}
