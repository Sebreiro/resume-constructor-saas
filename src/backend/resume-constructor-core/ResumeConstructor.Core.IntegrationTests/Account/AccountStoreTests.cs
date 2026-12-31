using System;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs at the account port of the data access layer, on the real host: a test opens a scope on the services
/// of its host, as a request does, asks the port, and reads the tables of the host's own database file. Every
/// account of these tests is made through the port and none through a route, so the tests decide alone which
/// queue rows their host stores. A sign-up writes the account, its consents, the queue row of the verification
/// e-mail and its mail stamp in one transaction, after the password was hashed.
/// </summary>
public sealed class AccountStoreTests
{
    /// <summary>
    /// A new address gives one account, one consent row per document with the version of the request and the
    /// creation time of the account, one pending queue row of the verification e-mail in the account's language
    /// that is due at the creation time, with an id that is a version 7 Guid of the host's clock, and one mail
    /// stamp of that kind at the creation time.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateAsync_NewAddress_WritesAccountConsentsQueueRowAndStamp()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto account = NewAccount(email: Email);

        bool made = await CreateAsync(services: factory.Services, account: account);

        made.ShouldBeTrue();
        StoredAccount stored = (await ReadAsync<StoredAccount>(factory: factory)).ShouldHaveSingleItem();
        stored.Id.ShouldBe(expected: account.Id);
        stored.Email.ShouldBe(expected: Email);
        stored.PasswordHash.ShouldNotBeNullOrWhiteSpace();
        AccountConsent[] consents = await ReadAsync<AccountConsent>(factory: factory);
        consents.Length.ShouldBe(expected: 2);
        ShouldBeConsent(consents: consents, account: account, kind: DocumentKind.Terms, version: TermsVersion);
        ShouldBeConsent(consents: consents, account: account, kind: DocumentKind.Privacy, version: PrivacyVersion);
        OutboxMessage message = (await ReadAsync<OutboxMessage>(factory: factory)).ShouldHaveSingleItem();
        ShouldBeTheVerificationMessage(message: message, account: account);
        AccountMailStamp stamp = (await ReadAsync<AccountMailStamp>(factory: factory)).ShouldHaveSingleItem();
        stamp.AccountId.ShouldBe(expected: account.Id);
        stamp.Kind.ShouldBe(expected: MailKind.VerifyEmail);
        stamp.LastQueuedAt.ShouldBe(expected: _createdAt);
    }

    /// <summary>
    /// A second call for the address of an account, written in another letter case, answers false and writes
    /// nothing: the row counts of every table stay as the first call left them.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateAsync_KnownAddress_AnswersFalseAndWritesNothing()
    {
        await using ResumeApiFactory factory = CreateFactory();
        bool madeFirst = await CreateAsync(services: factory.Services, account: NewAccount(email: Email));
        int[] before = await CountRowsAsync(factory: factory);

        bool made = await CreateAsync(services: factory.Services, account: NewAccount(email: EmailInAnotherCase));
        int[] after = await CountRowsAsync(factory: factory);

        madeFirst.ShouldBeTrue();
        made.ShouldBeFalse();
        after.ShouldBe(expected: before);
        before.ShouldBe(expected: [1, 2, 1, 1, 1]);
    }

    /// <summary>
    /// The password is hashed before the transaction opens. A stand-in around the registered hasher notes at
    /// each call whether the context of the request has a current transaction: for a new address and for a known
    /// address the hasher was called exactly once, with no transaction open, so a known address costs the hash
    /// that a new one costs and the one writer of the database is never held for the time of a hash.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateAsync_AnyAddress_HashesThePasswordBeforeTheTransactionOpens()
    {
        var transactionOpenAtHash = new ConcurrentQueue<bool>();
        await using ResumeApiFactory factory = CreateFactory(
                testServices: services => AddRecordingHasher(services: services, calls: transactionOpenAtHash));

        bool madeNew = await CreateAsync(services: factory.Services, account: NewAccount(email: Email));
        bool[] callsForNew = [.. transactionOpenAtHash];
        bool madeKnown = await CreateAsync(
                services: factory.Services,
                account: NewAccount(email: EmailInAnotherCase));
        bool[] callsForBoth = [.. transactionOpenAtHash];

        madeNew.ShouldBeTrue();
        callsForNew.ShouldBe(expected: [false]);
        madeKnown.ShouldBeFalse();
        callsForBoth.ShouldBe(expected: [false, false]);
    }

    /// <summary>
    /// A new account whose consent rows cannot be written is not made at all. The same document and version
    /// twice cannot be stored, so the call throws, with no address and no password in the exception, and
    /// afterwards no account, no consent, no queue row and no stamp exist. The scope of the failed call keeps
    /// nothing of it: the next call in the same scope stores its own account with its own rows.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateAsync_ConsentRowsCannotBeWritten_LeavesNoAccount()
    {
        await using ResumeApiFactory factory = CreateFactory();
        int[] before = await CountRowsAsync(factory: factory);
        var sameDocumentTwice = new AccountConsentDto(kind: DocumentKind.Terms, version: TermsVersion);
        NewAccountDto broken = NewAccount(email: Email, consents: [sameDocumentTwice, sameDocumentTwice]);
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore store = scope.ServiceProvider.GetRequiredService<IAccountStore>();

        Exception exception = await Should.ThrowAsync<Exception>(
                actual: () => store.CreateAsync(account: broken, cancellationToken: Token));
        int[] afterFailure = await CountRowsAsync(factory: factory);
        bool madeNext = await store.CreateAsync(account: NewAccount(email: OtherEmail), cancellationToken: Token);
        int[] afterNext = await CountRowsAsync(factory: factory);

        exception.ToString().ShouldNotContain(expected: Email, caseSensitivity: Case.Insensitive);
        exception.ToString().ShouldNotContain(expected: TestAccounts.Password, caseSensitivity: Case.Insensitive);
        afterFailure.ShouldBe(expected: before);
        before.ShouldBe(expected: [0, 0, 0, 0, 1]);
        madeNext.ShouldBeTrue();
        afterNext.ShouldBe(expected: [1, 2, 1, 1, 1]);
        (await ReadAsync<StoredAccount>(factory: factory)).ShouldHaveSingleItem().Email.ShouldBe(expected: OtherEmail);
    }

    /// <summary>
    /// Values that Identity refuses make the call throw and write nothing: a password that a password validator
    /// of the user manager refuses, which is found before the transaction opens, and an address that is no
    /// address, which is found inside it. The message of the failure is the error codes of Identity in a fixed
    /// sentence, so it holds neither the address nor the password.
    /// </summary>
    /// <param name="email">The address of the call.</param>
    /// <param name="password">The password of the call.</param>
    /// <param name="codes">The error codes of Identity that the failure names.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(Email, "", "PasswordTooShort, PasswordRequiresUniqueChars")]
    [InlineData("no-address-at-all", TestAccounts.Password, "InvalidEmail")]
    public async Task CreateAsync_ValuesIdentityRefuses_ThrowsAndWritesNothing(
            string email,
            string password,
            string codes)
    {
        await using ResumeApiFactory factory = CreateFactory();
        int[] before = await CountRowsAsync(factory: factory);
        NewAccountDto refused = NewAccount(email: email, password: password);

        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(
                actual: () => CreateAsync(services: factory.Services, account: refused));
        int[] after = await CountRowsAsync(factory: factory);

        exception.Message.ShouldBe(expected: $"Identity did not make the account: {codes}.");
        after.ShouldBe(expected: before);
        before.ShouldBe(expected: [0, 0, 0, 0, 1]);
    }

    /// <summary>
    /// Two calls for one new address at the same moment make one account: one call answers true, the other
    /// false, none throws, and the tables hold the rows of one sign-up. A stand-in around the registered hasher
    /// holds each call until both hash, so both reach the transaction together.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateAsync_SameNewAddressTwiceAtOnce_MakesOneAccount()
    {
        using var bothHash = new Barrier(participantCount: 2);
        await using ResumeApiFactory factory = CreateFactory(
                testServices: services => AddGatedHasher(services: services, gate: bothHash));
        IServiceProvider services = factory.Services;
        NewAccountDto first = NewAccount(email: Email);
        NewAccountDto second = NewAccount(email: EmailInAnotherCase);

        bool[] made = await Task.WhenAll(
                Task.Run(function: () => CreateAsync(services: services, account: first), cancellationToken: Token),
                Task.Run(function: () => CreateAsync(services: services, account: second), cancellationToken: Token));
        int[] rows = await CountRowsAsync(factory: factory);

        made.Count(predicate: answer => answer).ShouldBe(expected: 1);
        rows.ShouldBe(expected: [1, 2, 1, 1, 1]);
    }

    private const string Email = "Ada.Lovelace@Example.test";
    private const string EmailInAnotherCase = "aDA.lOVELACE@eXAMPLE.TEST";
    private const string OtherEmail = "Alan.Turing@Example.test";
    private const string Language = "es";
    private const string TermsVersion = "terms-of-the-test";
    private const string PrivacyVersion = "privacy-of-the-test";
    private const int CountedTables = 5;

    private static readonly DateTimeOffset _createdAt = new(
            year: 2027,
            month: 3,
            day: 4,
            hour: 5,
            minute: 6,
            second: 7,
            millisecond: 100,
            offset: TimeSpan.Zero);

    private static readonly DateTimeOffset _clockTime = _createdAt + TimeSpan.FromMilliseconds(milliseconds: 900);

    private static readonly TimeSpan _gateTimeout = TimeSpan.FromSeconds(seconds: 10);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static ResumeApiFactory CreateFactory(Action<IServiceCollection>? testServices = null)
    {
        var clock = new TestClock(now: _clockTime);
        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<TimeProvider>(implementationInstance: clock);
            testServices?.Invoke(obj: services);
        });
    }

    private static void AddRecordingHasher(IServiceCollection services, ConcurrentQueue<bool> calls)
    {
        services.AddSingleton(implementationInstance: calls);
        services.AddScoped<PasswordHasher<StoredAccount>>();
        services.AddScoped<IPasswordHasher<StoredAccount>, RecordingPasswordHasher>();
    }

    private static void AddGatedHasher(IServiceCollection services, Barrier gate)
    {
        services.AddSingleton(implementationInstance: gate);
        services.AddScoped<PasswordHasher<StoredAccount>>();
        services.AddScoped<IPasswordHasher<StoredAccount>, GatedPasswordHasher>();
    }

    private static NewAccountDto NewAccount(
            string email,
            string password = TestAccounts.Password,
            IReadOnlyList<AccountConsentDto>? consents = null)
    {
        return new NewAccountDto(
                id: Guid.CreateVersion7(timestamp: _createdAt),
                email: email,
                password: password,
                language: Language,
                createdAt: _createdAt,
                consents: consents ?? BothDocuments());
    }

    private static AccountConsentDto[] BothDocuments()
    {
        return
        [
            new AccountConsentDto(kind: DocumentKind.Terms, version: TermsVersion),
            new AccountConsentDto(kind: DocumentKind.Privacy, version: PrivacyVersion),
        ];
    }

    private static async Task<bool> CreateAsync(IServiceProvider services, NewAccountDto account)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        IAccountStore store = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        return await store.CreateAsync(account: account, cancellationToken: Token);
    }

    private static async Task<TEntity[]> ReadAsync<TEntity>(ResumeApiFactory factory)
            where TEntity : class
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<TEntity>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }

    private static async Task<int[]> CountRowsAsync(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        context.Model.GetEntityTypes().Count().ShouldBe(expected: CountedTables);
        return
        [
            await context.Set<StoredAccount>().CountAsync(cancellationToken: Token),
            await context.Set<AccountConsent>().CountAsync(cancellationToken: Token),
            await context.Set<OutboxMessage>().CountAsync(cancellationToken: Token),
            await context.Set<AccountMailStamp>().CountAsync(cancellationToken: Token),
            await context.Set<DataProtectionKey>().CountAsync(cancellationToken: Token),
        ];
    }

    private static void ShouldBeConsent(
            AccountConsent[] consents,
            NewAccountDto account,
            DocumentKind kind,
            string version)
    {
        AccountConsent consent = consents.Single(predicate: row => row.Kind == kind);
        consent.AccountId.ShouldBe(expected: account.Id);
        consent.Version.ShouldBe(expected: version);
        consent.AcceptedAt.ShouldBe(expected: account.CreatedAt);
    }

    private static void ShouldBeTheVerificationMessage(OutboxMessage message, NewAccountDto account)
    {
        message.AccountId.ShouldBe(expected: account.Id);
        message.Kind.ShouldBe(expected: MailKind.VerifyEmail);
        message.Language.ShouldBe(expected: Language);
        message.State.ShouldBe(expected: OutboxState.Pending);
        message.CreatedAt.ShouldBe(expected: account.CreatedAt);
        message.DueAt.ShouldBe(expected: account.CreatedAt);
        message.TakenAt.ShouldBeNull();
        message.Attempts.ShouldBe(expected: 0);
        message.Id.Version.ShouldBe(expected: 7);
        UnixMilliseconds(id: message.Id).ShouldBe(expected: _clockTime.ToUnixTimeMilliseconds());
    }

    private static long UnixMilliseconds(Guid id)
    {
        ulong firstEightBytes = BinaryPrimitives.ReadUInt64BigEndian(source: id.ToByteArray(bigEndian: true));
        return (long)(firstEightBytes >> 16);
    }

    /// <summary>
    /// The registered password hasher, with a note per call: whether the context of the scope had a current
    /// transaction when the password was hashed.
    /// </summary>
    private sealed class RecordingPasswordHasher : IPasswordHasher<StoredAccount>
    {
        /// <summary>Initializes a new instance of the <see cref="RecordingPasswordHasher"/> class.</summary>
        /// <param name="inner">The hasher of the product.</param>
        /// <param name="context">The context of the scope, which the account port writes through.</param>
        /// <param name="calls">The notes, one per call.</param>
        public RecordingPasswordHasher(
                PasswordHasher<StoredAccount> inner,
                ResumeDbContext context,
                ConcurrentQueue<bool> calls)
        {
            _inner = inner;
            _context = context;
            _calls = calls;
        }

        /// <inheritdoc />
        public string HashPassword(StoredAccount user, string password)
        {
            _calls.Enqueue(item: _context.Database.CurrentTransaction is not null);
            return _inner.HashPassword(user: user, password: password);
        }

        /// <inheritdoc />
        public PasswordVerificationResult VerifyHashedPassword(
                StoredAccount user,
                string hashedPassword,
                string providedPassword)
        {
            return _inner.VerifyHashedPassword(
                    user: user,
                    hashedPassword: hashedPassword,
                    providedPassword: providedPassword);
        }

        private readonly PasswordHasher<StoredAccount> _inner;
        private readonly ResumeDbContext _context;
        private readonly ConcurrentQueue<bool> _calls;
    }

    /// <summary>
    /// The registered password hasher behind a gate: a call waits until the other participant of the gate hashes
    /// too, or until the time-out, so two sign-ups leave the hash at the same moment.
    /// </summary>
    private sealed class GatedPasswordHasher : IPasswordHasher<StoredAccount>
    {
        /// <summary>Initializes a new instance of the <see cref="GatedPasswordHasher"/> class.</summary>
        /// <param name="inner">The hasher of the product.</param>
        /// <param name="gate">The gate that opens when every participant has arrived.</param>
        public GatedPasswordHasher(PasswordHasher<StoredAccount> inner, Barrier gate)
        {
            _inner = inner;
            _gate = gate;
        }

        /// <inheritdoc />
        public string HashPassword(StoredAccount user, string password)
        {
            _ = _gate.SignalAndWait(timeout: _gateTimeout);
            return _inner.HashPassword(user: user, password: password);
        }

        /// <inheritdoc />
        public PasswordVerificationResult VerifyHashedPassword(
                StoredAccount user,
                string hashedPassword,
                string providedPassword)
        {
            return _inner.VerifyHashedPassword(
                    user: user,
                    hashedPassword: hashedPassword,
                    providedPassword: providedPassword);
        }

        private readonly PasswordHasher<StoredAccount> _inner;
        private readonly Barrier _gate;
    }
}
