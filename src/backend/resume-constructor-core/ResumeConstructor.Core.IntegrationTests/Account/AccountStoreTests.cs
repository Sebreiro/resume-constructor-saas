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
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.DAL.Library;
using ResumeConstructor.Core.DAL.Outbox;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.DAL.Resumes;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Resumes;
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
        ShouldBePending(
                message: (await ReadAsync<OutboxMessage>(factory: factory)).ShouldHaveSingleItem(),
                accountId: account.Id,
                kind: MailKind.VerifyEmail,
                queuedAt: _createdAt,
                idTime: _clockTime);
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
        before.ShouldBe(expected: [1, 2, 1, 1, 1, 0, .. _noLibrary]);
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
        before.ShouldBe(expected: [0, 0, 0, 0, 1, 0, .. _noLibrary]);
        madeNext.ShouldBeTrue();
        afterNext.ShouldBe(expected: [1, 2, 1, 1, 1, 0, .. _noLibrary]);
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
        before.ShouldBe(expected: [0, 0, 0, 0, 1, 0, .. _noLibrary]);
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
        rows.ShouldBe(expected: [1, 2, 1, 1, 1, 0, .. _noLibrary]);
    }

    /// <summary>
    /// An account is found by its address in another letter case and with blanks around it, and the answer holds
    /// the id, the address as it was stored, an address that is not verified yet, and the language.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task FindByEmailAsync_AnotherLetterCaseAndSpaces_FindsTheAccount()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto account = await AddAccountAsync(factory: factory, email: Email);

        AccountDto? found = await AskAsync(
                factory: factory,
                question: store => store.FindByEmailAsync(email: $"  {EmailInAnotherCase} ", cancellationToken: Token));

        found.ShouldNotBeNull();
        found.Id.ShouldBe(expected: account.Id);
        found.Email.ShouldBe(expected: Email);
        found.EmailVerified.ShouldBeFalse();
        found.Language.ShouldBe(expected: Language);
    }

    /// <summary>An address that has no account gives nothing, also on a host that has another account.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task FindByEmailAsync_UnknownAddress_ReturnsNull()
    {
        await using ResumeApiFactory factory = CreateFactory();
        _ = await AddAccountAsync(factory: factory, email: Email);

        AccountDto? found = await AskAsync(
                factory: factory,
                question: store => store.FindByEmailAsync(email: OtherEmail, cancellationToken: Token));

        found.ShouldBeNull();
    }

    /// <summary>
    /// An account is found by its id, and the answer holds its address, its language and whether the address is
    /// verified: not verified for a new account, verified once the stored account is. The answer type has these
    /// four members and no other, so it holds no password hash and no security stamp.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task FindByIdAsync_KnownId_ReturnsEmailVerifiedFlagAndLanguage()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto account = await AddAccountAsync(factory: factory, email: Email);

        AccountDto? fresh = await AskAsync(
                factory: factory,
                question: store => store.FindByIdAsync(accountId: account.Id, cancellationToken: Token));
        await MarkVerifiedAsync(factory: factory, accountId: account.Id);
        AccountDto? verified = await AskAsync(
                factory: factory,
                question: store => store.FindByIdAsync(accountId: account.Id, cancellationToken: Token));

        fresh.ShouldNotBeNull();
        fresh.EmailVerified.ShouldBeFalse();
        verified.ShouldNotBeNull();
        verified.Id.ShouldBe(expected: account.Id);
        verified.Email.ShouldBe(expected: Email);
        verified.EmailVerified.ShouldBeTrue();
        verified.Language.ShouldBe(expected: Language);
        typeof(AccountDto).GetProperties().Select(selector: property => property.Name).ShouldBe(
                expected: ["Id", "Email", "EmailVerified", "Language"],
                ignoreOrder: true);
    }

    /// <summary>
    /// The language of an account is changed through the port: the stored account has the new code and a new
    /// concurrency stamp, because the user manager wrote it, and keeps its security stamp and its password hash.
    /// An id that has no account answers false.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SetLanguageAsync_KnownAccount_ChangesTheStoredLanguage()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto account = await AddAccountAsync(factory: factory, email: Email);
        StoredAccount before = (await ReadAsync<StoredAccount>(factory: factory)).ShouldHaveSingleItem();

        bool changed = await AskAsync(
                factory: factory,
                question: store => store.SetLanguageAsync(
                        accountId: account.Id,
                        language: OtherLanguage,
                        cancellationToken: Token));
        bool changedUnknown = await AskAsync(
                factory: factory,
                question: store => store.SetLanguageAsync(
                        accountId: Guid.NewGuid(),
                        language: OtherLanguage,
                        cancellationToken: Token));
        StoredAccount after = (await ReadAsync<StoredAccount>(factory: factory)).ShouldHaveSingleItem();

        changed.ShouldBeTrue();
        changedUnknown.ShouldBeFalse();
        before.Language.ShouldBe(expected: Language);
        after.Language.ShouldBe(expected: OtherLanguage);
        after.ConcurrencyStamp.ShouldNotBe(expected: before.ConcurrencyStamp, comparer: StringComparer.Ordinal);
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        after.PasswordHash.ShouldBe(expected: before.PasswordHash);
        after.Email.ShouldBe(expected: Email);
    }

    /// <summary>
    /// A language change that Identity refuses throws, with the error code of Identity in the message and
    /// nothing of the account, and stores nothing. The scope stays usable: the refused code is not left behind
    /// in its context, so the same scope still reads the stored language and can change it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task SetLanguageAsync_ChangeIdentityRefuses_ThrowsAndKeepsTheLanguage()
    {
        await using ResumeApiFactory factory = CreateFactory(
                testServices: services => services.AddScoped<IUserValidator<StoredAccount>, LanguageValidator>());
        NewAccountDto account = await AddAccountAsync(factory: factory, email: Email);
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore store = scope.ServiceProvider.GetRequiredService<IAccountStore>();

        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(
                actual: () => store.SetLanguageAsync(
                        accountId: account.Id,
                        language: RefusedLanguage,
                        cancellationToken: Token));
        StoredAccount stored = (await ReadAsync<StoredAccount>(factory: factory)).ShouldHaveSingleItem();
        AccountDto? found = await store.FindByIdAsync(accountId: account.Id, cancellationToken: Token);
        bool changed = await store.SetLanguageAsync(
                accountId: account.Id,
                language: OtherLanguage,
                cancellationToken: Token);
        StoredAccount after = (await ReadAsync<StoredAccount>(factory: factory)).ShouldHaveSingleItem();

        exception.Message.ShouldBe(
                expected: $"Identity did not store the language of the account: {LanguageValidator.Code}.");
        stored.Language.ShouldBe(expected: Language);
        found.ShouldNotBeNull();
        found.Language.ShouldBe(expected: Language);
        changed.ShouldBeTrue();
        after.Language.ShouldBe(expected: OtherLanguage);
    }

    /// <summary>
    /// A verification e-mail asked for one millisecond before the minute after the sign-up is over, with an
    /// interval of one minute, is not queued: the port answers false, no table gains a row and the mail stamp
    /// stays at the time of the sign-up.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task QueueMailAsync_WithinTheInterval_AnswersFalseAndWritesNoRow()
    {
        var clock = new TestClock(now: _clockTime);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        NewAccountDto account = await AddAccountAsync(factory: factory, email: Email);
        int[] before = await CountRowsAsync(factory: factory);
        clock.Advance(by: _oneMinute - _clockLead - TimeSpan.FromMilliseconds(milliseconds: 1));

        bool queued = await QueueAsync(
                factory: factory,
                accountId: account.Id,
                kind: MailKind.VerifyEmail,
                minimumInterval: _oneMinute);
        int[] after = await CountRowsAsync(factory: factory);

        queued.ShouldBeFalse();
        after.ShouldBe(expected: before);
        AccountMailStamp stamp = (await ReadAsync<AccountMailStamp>(factory: factory)).ShouldHaveSingleItem();
        stamp.LastQueuedAt.ShouldBe(expected: _createdAt);
    }

    /// <summary>
    /// A verification e-mail asked for exactly one minute after the sign-up, with an interval of one minute, is
    /// queued: the port answers true, the queue has a second pending row of that kind at the time of the clock,
    /// and the one mail stamp of the kind has moved to that time.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task QueueMailAsync_AfterTheInterval_WritesOneRowAndMovesTheStamp()
    {
        var clock = new TestClock(now: _clockTime);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        NewAccountDto account = await AddAccountAsync(factory: factory, email: Email);
        clock.Advance(by: _oneMinute - _clockLead);
        DateTimeOffset now = clock.GetUtcNow();

        bool queued = await QueueAsync(
                factory: factory,
                accountId: account.Id,
                kind: MailKind.VerifyEmail,
                minimumInterval: _oneMinute);
        OutboxMessage[] messages = await ReadAsync<OutboxMessage>(factory: factory);

        now.ShouldBe(expected: _createdAt + _oneMinute);
        queued.ShouldBeTrue();
        messages.Length.ShouldBe(expected: 2);
        ShouldBePending(
                message: messages.Single(predicate: message => message.CreatedAt == now),
                accountId: account.Id,
                kind: MailKind.VerifyEmail,
                queuedAt: now,
                idTime: now);
        AccountMailStamp stamp = (await ReadAsync<AccountMailStamp>(factory: factory)).ShouldHaveSingleItem();
        stamp.Kind.ShouldBe(expected: MailKind.VerifyEmail);
        stamp.LastQueuedAt.ShouldBe(expected: now);
    }

    /// <summary>
    /// The e-mail of another kind is not held back by the verification e-mail of the sign-up: a reset e-mail
    /// asked for right after the sign-up, with an interval of one minute, is queued, and gets a mail stamp of
    /// its own while the stamp of the verification e-mail stays.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task QueueMailAsync_AnotherKind_IsNotHeldBackByTheFirstKind()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto account = await AddAccountAsync(factory: factory, email: Email);

        bool queued = await QueueAsync(
                factory: factory,
                accountId: account.Id,
                kind: MailKind.ResetPassword,
                minimumInterval: _oneMinute);
        OutboxMessage[] messages = await ReadAsync<OutboxMessage>(factory: factory);
        AccountMailStamp[] stamps = await ReadAsync<AccountMailStamp>(factory: factory);

        queued.ShouldBeTrue();
        messages.Length.ShouldBe(expected: 2);
        ShouldBePending(
                message: messages.Single(predicate: message => message.Kind == MailKind.ResetPassword),
                accountId: account.Id,
                kind: MailKind.ResetPassword,
                queuedAt: _clockTime,
                idTime: _clockTime);
        stamps.Length.ShouldBe(expected: 2);
        stamps.Single(predicate: stamp => stamp.Kind == MailKind.VerifyEmail).LastQueuedAt
                .ShouldBe(expected: _createdAt);
        stamps.Single(predicate: stamp => stamp.Kind == MailKind.ResetPassword).LastQueuedAt
                .ShouldBe(expected: _clockTime);
    }

    /// <summary>
    /// An interval of zero always queues: two verification e-mails asked for one after the other are both
    /// queued, although the clock of the host stands before the mail stamp of the sign-up, and the stamp follows
    /// the clock.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task QueueMailAsync_ZeroInterval_AlwaysWrites()
    {
        var clock = new TestClock(now: _clockTime);
        await using ResumeApiFactory factory = CreateFactory(clock: clock);
        NewAccountDto account = await AddAccountAsync(factory: factory, email: Email);
        clock.Advance(by: -_oneMinute);
        DateTimeOffset now = clock.GetUtcNow();

        bool first = await QueueAsync(
                factory: factory,
                accountId: account.Id,
                kind: MailKind.VerifyEmail,
                minimumInterval: TimeSpan.Zero);
        bool second = await QueueAsync(
                factory: factory,
                accountId: account.Id,
                kind: MailKind.VerifyEmail,
                minimumInterval: TimeSpan.Zero);
        OutboxMessage[] messages = await ReadAsync<OutboxMessage>(factory: factory);

        now.ShouldBeLessThan(expected: _createdAt);
        first.ShouldBeTrue();
        second.ShouldBeTrue();
        messages.Length.ShouldBe(expected: 3);
        messages.Count(predicate: message => message.CreatedAt == now).ShouldBe(expected: 2);
        AccountMailStamp stamp = (await ReadAsync<AccountMailStamp>(factory: factory)).ShouldHaveSingleItem();
        stamp.LastQueuedAt.ShouldBe(expected: now);
    }

    /// <summary>
    /// An e-mail for an id that has no account is not queued: the port answers false and no table gains a row.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task QueueMailAsync_UnknownAccount_AnswersFalseAndWritesNoRow()
    {
        await using ResumeApiFactory factory = CreateFactory();
        _ = await AddAccountAsync(factory: factory, email: Email);
        int[] before = await CountRowsAsync(factory: factory);

        bool queued = await QueueAsync(
                factory: factory,
                accountId: Guid.NewGuid(),
                kind: MailKind.ResetPassword,
                minimumInterval: TimeSpan.Zero);
        int[] after = await CountRowsAsync(factory: factory);

        queued.ShouldBeFalse();
        after.ShouldBe(expected: before);
    }

    /// <summary>
    /// The verification token of an account holds only letters, digits, hyphens and underscores, so it is safe
    /// in the fragment of an address. It is the URL-safe form of a token of Identity: decoded, it is a token
    /// that Identity's default provider accepts for the verification of that account, and encoded again it is
    /// the same text.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateEmailVerificationTokenAsync_KnownAccount_ReturnsAUrlSafeToken()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto account = await AddAccountAsync(factory: factory, email: Email);

        string? token = await AskAsync(
                factory: factory,
                question: store => store.CreateEmailVerificationTokenAsync(
                        accountId: account.Id,
                        cancellationToken: Token));

        token.ShouldNotBeNull();
        token.ShouldMatch(regexPattern: UrlSafePattern);
        LinkToken.TryDecode(text: token, token: out string identityToken).ShouldBeTrue();
        LinkToken.Encode(token: identityToken).ShouldBe(expected: token);
        bool accepted = await IdentityAcceptsAsync(
                factory: factory,
                accountId: account.Id,
                provider: TokenOptions.DefaultProvider,
                purpose: UserManager<StoredAccount>.ConfirmEmailTokenPurpose,
                token: identityToken);
        accepted.ShouldBeTrue();
    }

    /// <summary>
    /// The reset token of an account is URL-safe too, and decoded it is a token that the provider of the reset
    /// link accepts for a reset of that account, and that Identity's default provider does not accept.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreatePasswordResetTokenAsync_KnownAccount_ReturnsATokenOfTheResetProvider()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto account = await AddAccountAsync(factory: factory, email: Email);

        string? token = await AskAsync(
                factory: factory,
                question: store => store.CreatePasswordResetTokenAsync(
                        accountId: account.Id,
                        cancellationToken: Token));

        token.ShouldNotBeNull();
        token.ShouldMatch(regexPattern: UrlSafePattern);
        LinkToken.TryDecode(text: token, token: out string identityToken).ShouldBeTrue();
        bool acceptedByResetProvider = await IdentityAcceptsAsync(
                factory: factory,
                accountId: account.Id,
                provider: PasswordResetTokenProvider.ProviderName,
                purpose: UserManager<StoredAccount>.ResetPasswordTokenPurpose,
                token: identityToken);
        bool acceptedByDefaultProvider = await IdentityAcceptsAsync(
                factory: factory,
                accountId: account.Id,
                provider: TokenOptions.DefaultProvider,
                purpose: UserManager<StoredAccount>.ResetPasswordTokenPurpose,
                token: identityToken);
        acceptedByResetProvider.ShouldBeTrue();
        acceptedByDefaultProvider.ShouldBeFalse();
    }

    /// <summary>An id that has no account gets no token, neither for the reset nor for the verification.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreatePasswordResetTokenAsync_UnknownAccount_ReturnsNull()
    {
        await using ResumeApiFactory factory = CreateFactory();
        _ = await AddAccountAsync(factory: factory, email: Email);
        var unknownId = Guid.NewGuid();

        string? reset = await AskAsync(
                factory: factory,
                question: store => store.CreatePasswordResetTokenAsync(
                        accountId: unknownId,
                        cancellationToken: Token));
        string? verification = await AskAsync(
                factory: factory,
                question: store => store.CreateEmailVerificationTokenAsync(
                        accountId: unknownId,
                        cancellationToken: Token));

        reset.ShouldBeNull();
        verification.ShouldBeNull();
    }

    /// <summary>
    /// Making tokens stores nothing: after a verification token and a reset token for an account, and a call for
    /// an id that has no account, no table has gained a row, and the row of the account is as it was, so no
    /// column holds a token.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateTokens_AnyAccount_StoreNoToken()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto account = await AddAccountAsync(factory: factory, email: Email);
        int[] before = await CountRowsAsync(factory: factory);
        StoredAccount accountBefore = (await ReadAsync<StoredAccount>(factory: factory)).ShouldHaveSingleItem();

        string? verification = await AskAsync(
                factory: factory,
                question: store => store.CreateEmailVerificationTokenAsync(
                        accountId: account.Id,
                        cancellationToken: Token));
        string? reset = await AskAsync(
                factory: factory,
                question: store => store.CreatePasswordResetTokenAsync(
                        accountId: account.Id,
                        cancellationToken: Token));
        _ = await AskAsync(
                factory: factory,
                question: store => store.CreatePasswordResetTokenAsync(
                        accountId: Guid.NewGuid(),
                        cancellationToken: Token));
        int[] after = await CountRowsAsync(factory: factory);
        StoredAccount accountAfter = (await ReadAsync<StoredAccount>(factory: factory)).ShouldHaveSingleItem();

        verification.ShouldNotBeNull();
        reset.ShouldNotBeNull();
        reset.ShouldNotBe(expected: verification, comparer: StringComparer.Ordinal);
        after.ShouldBe(expected: before);
        accountAfter.ConcurrencyStamp.ShouldBe(expected: accountBefore.ConcurrencyStamp);
        accountAfter.SecurityStamp.ShouldBe(expected: accountBefore.SecurityStamp);
        accountAfter.PasswordHash.ShouldBe(expected: accountBefore.PasswordHash);
    }

    /// <summary>
    /// An account with a full library and a resume with every form of a row is deleted by one statement, and the
    /// database leaves no row of it in any table. The keys between the tables of a resume and of a library, which
    /// delete nothing by themselves, do not stand in the way. Another account keeps its library and its resume.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task DeleteAccount_WithALibraryAndAResume_LeavesNoRowOfIt()
    {
        await using ResumeApiFactory factory = CreateFactory();
        Guid kept = await AddWithAResumeAsync(factory: factory, email: Email);
        int[] withoutTheOther = await CountRowsAsync(factory: factory);
        IReadOnlyList<string> rowsOfTheKept = await StoredLibraryRows.ReadAsync(factory: factory, accountId: kept);
        Guid deleted = await AddWithAResumeAsync(factory: factory, email: OtherEmail);
        int[] before = await CountRowsAsync(factory: factory);

        await LibraryCalls.RemoveAccountAsync(factory: factory, accountId: deleted);

        before[^_noLibrary.Length..].ShouldBe(
                expected: withoutTheOther[^_noLibrary.Length..].Select(selector: rows => rows * 2));
        withoutTheOther[^_noLibrary.Length..].ShouldAllBe(elementPredicate: rows => rows > 0);
        (await CountRowsAsync(factory: factory)).ShouldBe(expected: withoutTheOther);
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: deleted)).ShouldBeEmpty();
        (await StoredLibraryRows.ReadAsync(factory: factory, accountId: kept)).ShouldBe(expected: rowsOfTheKept);
    }

    /// <summary>
    /// A text that is not the URL-safe form of a token does not decode: an empty text, a text with a character
    /// outside the alphabet, a text of a length no encoding has, and a text whose bytes are no UTF-8 text.
    /// </summary>
    /// <param name="text">The text to decode.</param>
    [Theory]
    [InlineData("")]
    [InlineData("a+b/c=")]
    [InlineData("with space")]
    [InlineData("a")]
    [InlineData("_w")]
    public void TryDecode_TextThatIsNoToken_ReturnsFalse(string text)
    {
        bool decoded = LinkToken.TryDecode(text: text, token: out string token);

        decoded.ShouldBeFalse();
        token.ShouldBeEmpty();
    }

    private const string Email = "Ada.Lovelace@Example.test";
    private const string EmailInAnotherCase = "aDA.lOVELACE@eXAMPLE.TEST";
    private const string OtherEmail = "Alan.Turing@Example.test";
    private const string Language = "es";
    private const string OtherLanguage = "en";
    private const string RefusedLanguage = "xx";
    private const string UrlSafePattern = "^[A-Za-z0-9_-]+$";
    private const string TermsVersion = "terms-of-the-test";
    private const string PrivacyVersion = "privacy-of-the-test";
    private const int CountedEntities = 28;

    private static readonly DateTimeOffset _createdAt = new(
            year: 2027,
            month: 3,
            day: 4,
            hour: 5,
            minute: 6,
            second: 7,
            millisecond: 100,
            offset: TimeSpan.Zero);

    /// <summary>
    /// The counts of the 22 entities of a library and its resumes, which a sign-up leaves without a row.
    /// </summary>
    private static readonly int[] _noLibrary =
    [
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
    ];

    private static readonly TimeSpan _clockLead = TimeSpan.FromMilliseconds(milliseconds: 900);

    private static readonly DateTimeOffset _clockTime = _createdAt + _clockLead;

    private static readonly TimeSpan _oneMinute = TimeSpan.FromMinutes(minutes: 1);

    private static readonly TimeSpan _gateTimeout = TimeSpan.FromSeconds(seconds: 10);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static ResumeApiFactory CreateFactory(
            TestClock? clock = null,
            Action<IServiceCollection>? testServices = null)
    {
        TestClock hostClock = clock ?? new TestClock(now: _clockTime);
        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<TimeProvider>(implementationInstance: hostClock);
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

    private static async Task<NewAccountDto> AddAccountAsync(ResumeApiFactory factory, string email)
    {
        NewAccountDto account = NewAccount(email: email);
        bool made = await CreateAsync(services: factory.Services, account: account);
        made.ShouldBeTrue();
        return account;
    }

    private static async Task<Guid> AddWithAResumeAsync(ResumeApiFactory factory, string email)
    {
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: email);
        LibraryFiller.Filled library = await LibraryFiller.FillAsync(factory: factory, accountId: accountId);
        _ = await ResumeFiller.FillAsync(factory: factory, library: library);
        return accountId;
    }

    private static async Task<TAnswer> AskAsync<TAnswer>(
            ResumeApiFactory factory,
            Func<IAccountStore, Task<TAnswer>> question)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        return await question(scope.ServiceProvider.GetRequiredService<IAccountStore>());
    }

    private static async Task<bool> QueueAsync(
            ResumeApiFactory factory,
            Guid accountId,
            MailKind kind,
            TimeSpan minimumInterval)
    {
        return await AskAsync(
                factory: factory,
                question: store => store.QueueMailAsync(
                        accountId: accountId,
                        kind: kind,
                        minimumInterval: minimumInterval,
                        cancellationToken: Token));
    }

    private static async Task MarkVerifiedAsync(ResumeApiFactory factory, Guid accountId)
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

    private static async Task<bool> IdentityAcceptsAsync(
            ResumeApiFactory factory,
            Guid accountId,
            string provider,
            string purpose,
            string token)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        UserManager<StoredAccount> users = scope.ServiceProvider.GetRequiredService<UserManager<StoredAccount>>();
        StoredAccount? account = await users.FindByIdAsync(userId: accountId.ToString());
        account.ShouldNotBeNull();
        return await users.VerifyUserTokenAsync(
                user: account,
                tokenProvider: provider,
                purpose: purpose,
                token: token);
    }

    private static async Task<TEntity[]> ReadAsync<TEntity>(ResumeApiFactory factory)
            where TEntity : class
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        return await context.Set<TEntity>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }

    /// <summary>
    /// Counts the rows of every entity of the model. The rows of a library and of a resume are counted with the
    /// query filters lifted: the context has no owner, so it would count none of them, whatever is stored.
    /// </summary>
    private static async Task<int[]> CountRowsAsync(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(cancellationToken: Token);
        context.Model.GetEntityTypes().Count().ShouldBe(expected: CountedEntities);
        return
        [
            await context.Set<StoredAccount>().CountAsync(cancellationToken: Token),
            await context.Set<AccountConsent>().CountAsync(cancellationToken: Token),
            await context.Set<OutboxMessage>().CountAsync(cancellationToken: Token),
            await context.Set<AccountMailStamp>().CountAsync(cancellationToken: Token),
            await context.Set<DataProtectionKey>().CountAsync(cancellationToken: Token),
            await context.Set<IdentityUserLogin<Guid>>().CountAsync(cancellationToken: Token),
            await CountOfEveryOwnerAsync(rows: context.Set<LibraryCounter>()),
            await CountOfEveryOwnerAsync(rows: context.Set<Profile>()),
            await CountOfEveryOwnerAsync(rows: context.Set<LibraryItem>()),
            await CountOfEveryOwnerAsync(rows: context.Set<Contact>()),
            await CountOfEveryOwnerAsync(rows: context.Set<Job>()),
            await CountOfEveryOwnerAsync(rows: context.Set<Role>()),
            await CountOfEveryOwnerAsync(rows: context.Set<Bullet>()),
            await CountOfEveryOwnerAsync(rows: context.Set<Summary>()),
            await CountOfEveryOwnerAsync(rows: context.Set<SkillGroup>()),
            await CountOfEveryOwnerAsync(rows: context.Set<Skill>()),
            await CountOfEveryOwnerAsync(rows: context.Set<Education>()),
            await CountOfEveryOwnerAsync(rows: context.Set<SpokenLanguage>()),
            await CountOfEveryOwnerAsync(rows: context.Set<Project>()),
            await CountOfEveryOwnerAsync(rows: context.Set<Certification>()),
            await CountOfEveryOwnerAsync(rows: context.Set<CustomSection>()),
            await CountOfEveryOwnerAsync(rows: context.Set<CustomItem>()),
            await CountOfEveryOwnerAsync(rows: context.Set<Resume>()),
            await CountOfEveryOwnerAsync(rows: context.Set<ResumeItem>()),
            await CountOfEveryOwnerAsync(rows: context.Set<ResumeSection>()),
            await CountOfEveryOwnerAsync(rows: context.Set<ResumeRevision>()),
            await CountOfEveryOwnerAsync(rows: context.Set<ChangeSet>()),
            await CountOfEveryOwnerAsync(rows: context.Set<ChangeEntry>()),
        ];
    }

    private static async Task<int> CountOfEveryOwnerAsync<TEntity>(IQueryable<TEntity> rows)
            where TEntity : class
    {
        return await rows.IgnoreQueryFilters().CountAsync(cancellationToken: Token);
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

    private static void ShouldBePending(
            OutboxMessage message,
            Guid accountId,
            MailKind kind,
            DateTimeOffset queuedAt,
            DateTimeOffset idTime)
    {
        message.AccountId.ShouldBe(expected: accountId);
        message.Kind.ShouldBe(expected: kind);
        message.Language.ShouldBe(expected: Language);
        message.State.ShouldBe(expected: OutboxState.Pending);
        message.CreatedAt.ShouldBe(expected: queuedAt);
        message.DueAt.ShouldBe(expected: queuedAt);
        message.TakenAt.ShouldBeNull();
        message.Attempts.ShouldBe(expected: 0);
        message.Id.Version.ShouldBe(expected: 7);
        UnixMilliseconds(id: message.Id).ShouldBe(expected: idTime.ToUnixTimeMilliseconds());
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

    /// <summary>
    /// A user validator beside the one of the product, which refuses one language code, so a change of the
    /// language can be refused by Identity.
    /// </summary>
    private sealed class LanguageValidator : IUserValidator<StoredAccount>
    {
        /// <summary>The error code of the refusal.</summary>
        public const string Code = "LanguageOfTheTestRefused";

        /// <inheritdoc />
        public Task<IdentityResult> ValidateAsync(UserManager<StoredAccount> manager, StoredAccount user)
        {
            if (user.Language is RefusedLanguage)
            {
                var error = new IdentityError { Code = Code, Description = Code };
                return Task.FromResult(result: IdentityResult.Failed(errors: error));
            }

            return Task.FromResult(result: IdentityResult.Success);
        }
    }
}
