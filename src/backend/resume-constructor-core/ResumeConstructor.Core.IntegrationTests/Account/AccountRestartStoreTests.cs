using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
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
/// Proofs at the restart port of the data access layer, on the real host: a test opens a scope on the services
/// of its host, as a request does, asks the port, and reads the tables of the host's own database file. The port
/// starts the sign-up of an account whose address is not verified again, and it makes an account that is linked
/// to an identity provider, in the place of an unverified account that holds the address. An account with a
/// password is made through the account port and none through a route, so the tests decide alone which queue
/// rows their host stores. A test that needs two calls at the same moment holds each at the start of its
/// transaction until both have arrived.
/// </summary>
public sealed class AccountRestartStoreTests
{
    /// <summary>
    /// A restart of an account whose address is not verified removes the password hash, gives the account a new
    /// security stamp, stores the language of the restart, and replaces the two consent rows with the versions
    /// and the time of the restart. The account keeps its id, its address and its creation time, and its
    /// address stays unverified.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RestartSignUpAsync_UnverifiedAccount_RemovesTheHashRenewsTheStampAndReplacesConsentsAndLanguage()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto account = await AddUnverifiedAsync(factory: factory, email: Email);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: account.Id);

        bool restarted = await RestartAsync(factory: factory, restart: Restart(accountId: account.Id, at: _later));
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: account.Id);

        restarted.ShouldBeTrue();
        before.PasswordHash.ShouldNotBeNullOrWhiteSpace();
        after.PasswordHash.ShouldBeNull();
        after.SecurityStamp.ShouldNotBeNullOrWhiteSpace();
        after.SecurityStamp.ShouldNotBe(expected: before.SecurityStamp, comparer: StringComparer.Ordinal);
        after.Language.ShouldBe(expected: NewLanguage);
        after.EmailConfirmed.ShouldBeFalse();
        after.Email.ShouldBe(expected: Email);
        after.CreatedAt.ShouldBe(expected: _createdAt);
        ShouldBeNewConsents(consents: await ReadAsync<AccountConsent>(factory: factory), accountId: account.Id);
    }

    /// <summary>
    /// A restart of an unverified account that has no password hash, as after an earlier restart, still gives
    /// the account a new security stamp and stores the consents and the language of the restart. An account
    /// that had no verification e-mail before gets its first one: one queue row and one mail stamp of that kind.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RestartSignUpAsync_UnverifiedAccountWithoutAHash_StillRenewsTheStamp()
    {
        await using ResumeApiFactory factory = CreateFactory();
        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: Email);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: accountId);

        bool restarted = await RestartAsync(
                factory: factory,
                restart: Restart(accountId: accountId, at: _later, mailInterval: _oneMinute));
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);

        restarted.ShouldBeTrue();
        before.PasswordHash.ShouldBeNull();
        after.PasswordHash.ShouldBeNull();
        after.SecurityStamp.ShouldNotBeNullOrWhiteSpace();
        after.SecurityStamp.ShouldNotBe(expected: before.SecurityStamp, comparer: StringComparer.Ordinal);
        after.Language.ShouldBe(expected: NewLanguage);
        ShouldBeNewConsents(consents: await ReadAsync<AccountConsent>(factory: factory), accountId: accountId);
        ShouldBeVerificationMail(
                message: (await ReadAsync<OutboxMessage>(factory: factory)).ShouldHaveSingleItem(),
                accountId: accountId,
                queuedAt: _later);
        AccountMailStamp stamp = (await ReadAsync<AccountMailStamp>(factory: factory)).ShouldHaveSingleItem();
        stamp.Kind.ShouldBe(expected: MailKind.VerifyEmail);
        stamp.LastQueuedAt.ShouldBe(expected: _later);
    }

    /// <summary>
    /// An account whose address is verified is not restarted: the port answers false, and the account row with
    /// its password hash, its stamps and its language, its consent rows, the queue and the mail stamps are as
    /// they were.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RestartSignUpAsync_VerifiedAccount_ChangesNothingAndReturnsFalse()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto account = await AddUnverifiedAsync(factory: factory, email: Email);
        await MarkVerifiedAsync(factory: factory, accountId: account.Id);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: account.Id);
        int[] rowsBefore = await CountRowsAsync(factory: factory);

        bool restarted = await RestartAsync(factory: factory, restart: Restart(accountId: account.Id, at: _later));
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: account.Id);

        restarted.ShouldBeFalse();
        ShouldBeSameRow(before: before, after: after);
        after.EmailConfirmed.ShouldBeTrue();
        (await CountRowsAsync(factory: factory)).ShouldBe(expected: rowsBefore);
        rowsBefore.ShouldBe(expected: [1, 2, 1, 1, 0]);
        ShouldBeFirstConsents(consents: await ReadAsync<AccountConsent>(factory: factory), accountId: account.Id);
    }

    /// <summary>
    /// An id that has no account is not restarted: the port answers false, and the account of another address
    /// and every row stored for it are as they were.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RestartSignUpAsync_MissingAccount_ReturnsFalse()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto other = await AddUnverifiedAsync(factory: factory, email: OtherEmail);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: other.Id);
        int[] rowsBefore = await CountRowsAsync(factory: factory);

        bool restarted = await RestartAsync(
                factory: factory,
                restart: Restart(accountId: Guid.NewGuid(), at: _later));

        restarted.ShouldBeFalse();
        ShouldBeSameRow(before: before, after: await ReadAccountAsync(factory: factory, accountId: other.Id));
        (await CountRowsAsync(factory: factory)).ShouldBe(expected: rowsBefore);
    }

    /// <summary>
    /// A restart one millisecond before the mail interval after the sign-up is over is made, so the password
    /// hash is gone and the security stamp is new, but it queues no second verification e-mail: the queue holds
    /// the one row of the sign-up, and the mail stamp stays at the time of the sign-up.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RestartSignUpAsync_InsideTheMailInterval_QueuesNoSecondMail()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto account = await AddUnverifiedAsync(factory: factory, email: Email);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: account.Id);
        DateTimeOffset justInside = _createdAt + _oneMinute - TimeSpan.FromMilliseconds(milliseconds: 1);

        bool restarted = await RestartAsync(
                factory: factory,
                restart: Restart(accountId: account.Id, at: justInside, mailInterval: _oneMinute));
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: account.Id);

        restarted.ShouldBeTrue();
        after.PasswordHash.ShouldBeNull();
        after.SecurityStamp.ShouldNotBe(expected: before.SecurityStamp, comparer: StringComparer.Ordinal);
        OutboxMessage message = (await ReadAsync<OutboxMessage>(factory: factory)).ShouldHaveSingleItem();
        message.CreatedAt.ShouldBe(expected: _createdAt);
        AccountMailStamp stamp = (await ReadAsync<AccountMailStamp>(factory: factory)).ShouldHaveSingleItem();
        stamp.LastQueuedAt.ShouldBe(expected: _createdAt);
    }

    /// <summary>
    /// A restart exactly the mail interval after the sign-up queues the verification e-mail again: the queue has
    /// a second pending row of that kind, in the language of the restart and due at its time, and the one mail
    /// stamp of the kind has moved to that time.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RestartSignUpAsync_AfterTheMailInterval_QueuesTheVerificationMailAgain()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto account = await AddUnverifiedAsync(factory: factory, email: Email);
        DateTimeOffset atTheEnd = _createdAt + _oneMinute;

        bool restarted = await RestartAsync(
                factory: factory,
                restart: Restart(accountId: account.Id, at: atTheEnd, mailInterval: _oneMinute));
        OutboxMessage[] messages = await ReadAsync<OutboxMessage>(factory: factory);

        restarted.ShouldBeTrue();
        messages.Length.ShouldBe(expected: 2);
        ShouldBeVerificationMail(
                message: messages.Single(predicate: message => message.CreatedAt == atTheEnd),
                accountId: account.Id,
                queuedAt: atTheEnd);
        AccountMailStamp stamp = (await ReadAsync<AccountMailStamp>(factory: factory)).ShouldHaveSingleItem();
        stamp.Kind.ShouldBe(expected: MailKind.VerifyEmail);
        stamp.LastQueuedAt.ShouldBe(expected: atTheEnd);
    }

    /// <summary>
    /// An account that was verified after the request read it is treated as a verified one. The scope of the
    /// test reads the unverified account, as a sign-up does before it restarts; then the address is verified
    /// through the link port in another scope; then the first scope asks for the restart. The port answers
    /// false, and the password hash and the consent rows of the account are as they were.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RestartSignUpAsync_AccountVerifiedAfterItWasRead_ChangesNothingAndReturnsFalse()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto account = await AddUnverifiedAsync(factory: factory, email: Email);
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        AccountDto? read = await scope.ServiceProvider.GetRequiredService<IAccountStore>()
                .FindByEmailAsync(email: Email, cancellationToken: Token);
        await VerifyThroughTheLinkAsync(factory: factory, accountId: account.Id);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: account.Id);

        bool restarted = await scope.ServiceProvider.GetRequiredService<IAccountRestartStore>()
                .RestartSignUpAsync(restart: Restart(accountId: account.Id, at: _later), cancellationToken: Token);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: account.Id);

        read.ShouldNotBeNull();
        read.EmailVerified.ShouldBeFalse();
        restarted.ShouldBeFalse();
        before.EmailConfirmed.ShouldBeTrue();
        ShouldBeSameRow(before: before, after: after);
        ShouldBeFirstConsents(consents: await ReadAsync<AccountConsent>(factory: factory), accountId: account.Id);
    }

    /// <summary>
    /// A restart that another request beat is made again. The scope of the test reads the unverified account;
    /// then another scope changes the language of the account, which gives the row a new version; then the
    /// first scope asks for the restart. The port answers true, the password hash is gone, and the language is
    /// the one of the restart.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RestartSignUpAsync_AccountChangedAfterItWasRead_IsMadeOnTheNewRow()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto account = await AddUnverifiedAsync(factory: factory, email: Email);
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        _ = await scope.ServiceProvider.GetRequiredService<IAccountStore>()
                .FindByEmailAsync(email: Email, cancellationToken: Token);
        await ChangeLanguageAsync(factory: factory, accountId: account.Id, language: ThirdLanguage);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: account.Id);

        bool restarted = await scope.ServiceProvider.GetRequiredService<IAccountRestartStore>()
                .RestartSignUpAsync(restart: Restart(accountId: account.Id, at: _later), cancellationToken: Token);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: account.Id);

        before.Language.ShouldBe(expected: ThirdLanguage);
        restarted.ShouldBeTrue();
        after.PasswordHash.ShouldBeNull();
        after.SecurityStamp.ShouldNotBe(expected: before.SecurityStamp, comparer: StringComparer.Ordinal);
        after.Language.ShouldBe(expected: NewLanguage);
        ShouldBeNewConsents(consents: await ReadAsync<AccountConsent>(factory: factory), accountId: account.Id);
    }

    /// <summary>
    /// A try that another request beat leaves one line, at <c>Information</c>, with its number and the code of
    /// Identity. The line holds neither the account nor the address.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RestartSignUpAsync_AccountChangedAfterItWasRead_WritesOneLineWithTheCode()
    {
        using var logs = new EveryLogEntry();
        await using ResumeApiFactory factory = CreateFactory(logs: logs);
        NewAccountDto account = await AddUnverifiedAsync(factory: factory, email: Email);
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        _ = await scope.ServiceProvider.GetRequiredService<IAccountStore>()
                .FindByEmailAsync(email: Email, cancellationToken: Token);
        await ChangeLanguageAsync(factory: factory, accountId: account.Id, language: ThirdLanguage);

        await scope.ServiceProvider.GetRequiredService<IAccountRestartStore>()
                .RestartSignUpAsync(restart: Restart(accountId: account.Id, at: _later), cancellationToken: Token);

        LoggedEntry line = BeatenLines(logs: logs).ShouldHaveSingleItem();
        line.Category.ShouldBe(expected: typeof(AccountRestartStore).FullName);
        line.Level.ShouldBe(expected: LogLevel.Information);
        line.Text.ShouldContain(expected: "The try 1 to change an account was not stored: ConcurrencyFailure");
        EveryLogEntry.ShouldHoldNone(
                entries: [line],
                secrets:
                [
                    new LoggedSecret(name: "the account", value: account.Id.ToString(), ignoresCase: true),
                    new LoggedSecret(name: "the address", value: Email, ignoresCase: true),
                ]);
    }

    /// <summary>
    /// A new account whose link cannot be written leaves one line for each of the first four tries, with its number
    /// and the kind of the error, and the error of the fifth reaches the caller. No line holds the address or the
    /// subject.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateLinkedAsync_InsertAlwaysFails_WritesALineForEachTryThatIsMadeAgain()
    {
        using var logs = new EveryLogEntry();
        var failing = new FailingInsertInterceptor(table: "account_login", failures: 5);
        await using ResumeApiFactory factory = CreateFactory(logs: logs, failing: failing);

        await Should.ThrowAsync<DbUpdateException>(
                actual: () => CreateLinkedAsync(services: factory.Services, account: Linked(email: Email)));

        LoggedEntry[] lines = BeatenLines(logs: logs);
        string[] causes = [.. lines.Select(selector: line => line.Text.Split(separator: " | ")[1])];
        causes.ShouldBe(expected: Enumerable.Range(start: 1, count: 4).Select(selector: attempt =>
                $"The try {attempt} to change an account was not stored: InvalidOperationException"));
        EveryLogEntry.ShouldHoldNone(
                entries: lines,
                secrets:
                [
                    new LoggedSecret(name: "the address", value: Email, ignoresCase: true),
                    new LoggedSecret(name: "the subject", value: Subject),
                ]);
    }

    /// <summary>
    /// A new address gives one account with the id, the address and the language of the call, a verified
    /// address, a security stamp and no password hash, one consent row per document with the version and the
    /// time of the call, and the link to the subject of the provider. No e-mail is queued and no mail stamp is
    /// stored.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateLinkedAsync_NewAddress_MakesAVerifiedAccountWithoutAHashWithConsentsAndTheLink()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewLinkedAccountDto account = Linked(email: Email);

        LinkedAccountOutcome outcome = await CreateLinkedAsync(services: factory.Services, account: account);

        outcome.ShouldBe(expected: LinkedAccountOutcome.Created);
        StoredAccount stored = (await ReadAsync<StoredAccount>(factory: factory)).ShouldHaveSingleItem();
        stored.Id.ShouldBe(expected: account.Id);
        stored.Email.ShouldBe(expected: Email);
        stored.EmailConfirmed.ShouldBeTrue();
        stored.PasswordHash.ShouldBeNull();
        stored.SecurityStamp.ShouldNotBeNullOrWhiteSpace();
        stored.Language.ShouldBe(expected: NewLanguage);
        stored.CreatedAt.ShouldBe(expected: _later);
        ShouldBeNewConsents(consents: await ReadAsync<AccountConsent>(factory: factory), accountId: account.Id);
        IdentityUserLogin<Guid> link = (await ReadAsync<IdentityUserLogin<Guid>>(factory: factory))
                .ShouldHaveSingleItem();
        link.UserId.ShouldBe(expected: account.Id);
        link.LoginProvider.ShouldBe(expected: AccountLoginProviders.Google);
        link.ProviderKey.ShouldBe(expected: Subject);
        (await ReadAsync<OutboxMessage>(factory: factory)).ShouldBeEmpty();
        (await ReadAsync<AccountMailStamp>(factory: factory)).ShouldBeEmpty();
    }

    /// <summary>
    /// An unverified account that holds the address, written in another letter case, is deleted whole and a new
    /// account is made: the old id is gone with its password hash, its consent rows, its mail stamp and its
    /// queued e-mail, and the one account that is left has the id of the call, a verified address, no password
    /// hash, the consent rows of the call and the link.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateLinkedAsync_UnverifiedAccountOfTheAddress_DeletesItWholeAndMakesANewId()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto unverified = await AddUnverifiedAsync(factory: factory, email: Email);
        int[] rowsBefore = await CountRowsAsync(factory: factory);
        NewLinkedAccountDto account = Linked(email: EmailInAnotherCase);

        LinkedAccountOutcome outcome = await CreateLinkedAsync(services: factory.Services, account: account);

        outcome.ShouldBe(expected: LinkedAccountOutcome.Created);
        rowsBefore.ShouldBe(expected: [1, 2, 1, 1, 0]);
        (await CountRowsAsync(factory: factory)).ShouldBe(expected: [1, 2, 0, 0, 1]);
        StoredAccount stored = (await ReadAsync<StoredAccount>(factory: factory)).ShouldHaveSingleItem();
        stored.Id.ShouldBe(expected: account.Id);
        stored.Id.ShouldNotBe(expected: unverified.Id);
        stored.Email.ShouldBe(expected: EmailInAnotherCase);
        stored.EmailConfirmed.ShouldBeTrue();
        stored.PasswordHash.ShouldBeNull();
        ShouldBeNewConsents(consents: await ReadAsync<AccountConsent>(factory: factory), accountId: account.Id);
        (await ReadAsync<IdentityUserLogin<Guid>>(factory: factory)).ShouldHaveSingleItem().UserId
                .ShouldBe(expected: account.Id);
    }

    /// <summary>
    /// A verified account that holds the address, written in another letter case, is neither opened nor
    /// replaced: the port answers "address taken", the account row and every row stored for it are as they
    /// were, and no link is stored.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateLinkedAsync_VerifiedAccountOfTheAddress_AnswersAddressTakenAndChangesNothing()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto verified = await AddUnverifiedAsync(factory: factory, email: Email);
        await MarkVerifiedAsync(factory: factory, accountId: verified.Id);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: verified.Id);
        int[] rowsBefore = await CountRowsAsync(factory: factory);

        LinkedAccountOutcome outcome = await CreateLinkedAsync(
                services: factory.Services,
                account: Linked(email: EmailInAnotherCase));

        outcome.ShouldBe(expected: LinkedAccountOutcome.AddressTaken);
        ShouldBeSameRow(before: before, after: await ReadAccountAsync(factory: factory, accountId: verified.Id));
        (await CountRowsAsync(factory: factory)).ShouldBe(expected: rowsBefore);
        rowsBefore.ShouldBe(expected: [1, 2, 1, 1, 0]);
    }

    /// <summary>
    /// A subject that another account holds is answered "key in use", and the whole call is undone: the
    /// unverified account that holds the address is still there with its password hash, its consent rows, its
    /// queued e-mail and its mail stamp, no second account of the address exists, and the link still belongs to
    /// the other account. A subject in use is answered the same way when nobody holds the address.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateLinkedAsync_SubjectOfAnotherAccount_AnswersKeyInUseAndKeepsTheUnverifiedAccount()
    {
        await using ResumeApiFactory factory = CreateFactory();
        Guid holderOfTheSubject = await TestAccounts.AddStoredAsync(factory: factory, email: OtherEmail);
        await MarkVerifiedAsync(factory: factory, accountId: holderOfTheSubject);
        await AddLinkAsync(factory: factory, accountId: holderOfTheSubject);
        NewAccountDto unverified = await AddUnverifiedAsync(factory: factory, email: Email);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: unverified.Id);
        int[] rowsBefore = await CountRowsAsync(factory: factory);

        LinkedAccountOutcome outcome = await CreateLinkedAsync(
                services: factory.Services,
                account: Linked(email: Email));
        LinkedAccountOutcome forAFreeAddress = await CreateLinkedAsync(
                services: factory.Services,
                account: Linked(email: ThirdEmail));

        outcome.ShouldBe(expected: LinkedAccountOutcome.KeyInUse);
        forAFreeAddress.ShouldBe(expected: LinkedAccountOutcome.KeyInUse);
        ShouldBeSameRow(before: before, after: await ReadAccountAsync(factory: factory, accountId: unverified.Id));
        before.PasswordHash.ShouldNotBeNullOrWhiteSpace();
        (await CountRowsAsync(factory: factory)).ShouldBe(expected: rowsBefore);
        rowsBefore.ShouldBe(expected: [2, 2, 1, 1, 1]);
        (await ReadAsync<IdentityUserLogin<Guid>>(factory: factory)).ShouldHaveSingleItem().UserId
                .ShouldBe(expected: holderOfTheSubject);
    }

    /// <summary>
    /// Two calls with one subject at the same moment make one account: one call answers "created" and none
    /// throws, whether the two calls name one address or two. The other call answers "address taken" for the
    /// same address and "key in use" for another one. The tables hold one account, its two consent rows and one
    /// link. Both calls are held at the start of their transaction until both have arrived.
    /// </summary>
    /// <param name="otherEmail">The address of the second call.</param>
    /// <param name="otherOutcome">What the call that did not make the account answers.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(EmailInAnotherCase, LinkedAccountOutcome.AddressTaken)]
    [InlineData(OtherEmail, LinkedAccountOutcome.KeyInUse)]
    public async Task CreateLinkedAsync_SameSubjectTwiceAtOnce_MakesOneAccount(
            string otherEmail,
            LinkedAccountOutcome otherOutcome)
    {
        var seam = new WriteSeam();
        await using ResumeApiFactory factory = CreateFactory(seam: seam);
        IServiceProvider services = factory.Services;
        NewLinkedAccountDto first = Linked(email: Email);
        NewLinkedAccountDto second = Linked(email: otherEmail);
        var gate = new PairGate();
        seam.BeforeWrite = gate.PassAsync;

        LinkedAccountOutcome[] outcomes = await Task.WhenAll(
                Task.Run(
                        function: () => CreateLinkedAsync(services: services, account: first),
                        cancellationToken: Token),
                Task.Run(
                        function: () => CreateLinkedAsync(services: services, account: second),
                        cancellationToken: Token));
        seam.BeforeWrite = null;

        outcomes.Count(predicate: outcome => outcome == LinkedAccountOutcome.Created).ShouldBe(expected: 1);
        outcomes.Count(predicate: outcome => outcome == otherOutcome).ShouldBe(expected: 1);
        (await CountRowsAsync(factory: factory)).ShouldBe(expected: [1, 2, 0, 0, 1]);
        StoredAccount stored = (await ReadAsync<StoredAccount>(factory: factory)).ShouldHaveSingleItem();
        (await ReadAsync<IdentityUserLogin<Guid>>(factory: factory)).ShouldHaveSingleItem().UserId
                .ShouldBe(expected: stored.Id);
    }

    /// <summary>
    /// A linked account whose consent rows cannot be written is not made at all, and the unverified account it
    /// would have replaced is not deleted. The same document and version twice cannot be stored, so the call
    /// throws, with no address and no subject in the exception, and afterwards every table is as it was. The
    /// scope of the failed call keeps nothing of it: the next call in the same scope makes its account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task CreateLinkedAsync_ConsentRowsCannotBeWritten_KeepsTheUnverifiedAccount()
    {
        await using ResumeApiFactory factory = CreateFactory();
        NewAccountDto unverified = await AddUnverifiedAsync(factory: factory, email: Email);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: unverified.Id);
        int[] rowsBefore = await CountRowsAsync(factory: factory);
        var sameDocumentTwice = new AccountConsentDto(kind: DocumentKind.Terms, version: NewTerms);
        NewLinkedAccountDto broken = Linked(email: Email, consents: [sameDocumentTwice, sameDocumentTwice]);
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountRestartStore store = scope.ServiceProvider.GetRequiredService<IAccountRestartStore>();

        Exception exception = await Should.ThrowAsync<Exception>(
                actual: () => store.CreateLinkedAsync(account: broken, cancellationToken: Token));
        int[] rowsAfterFailure = await CountRowsAsync(factory: factory);
        StoredAccount afterFailure = await ReadAccountAsync(factory: factory, accountId: unverified.Id);
        LinkedAccountOutcome next = await store.CreateLinkedAsync(
                account: Linked(email: Email),
                cancellationToken: Token);

        exception.ToString().ShouldNotContain(expected: Email, caseSensitivity: Case.Insensitive);
        exception.ToString().ShouldNotContain(expected: Subject, caseSensitivity: Case.Insensitive);
        rowsAfterFailure.ShouldBe(expected: rowsBefore);
        ShouldBeSameRow(before: before, after: afterFailure);
        next.ShouldBe(expected: LinkedAccountOutcome.Created);
        (await CountRowsAsync(factory: factory)).ShouldBe(expected: [1, 2, 0, 0, 1]);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string EmailInAnotherCase = "ADA.Lovelace@Example.TEST";
    private const string OtherEmail = "alan.turing@example.test";
    private const string ThirdEmail = "grace.hopper@example.test";
    private const string Language = TestAccounts.Language;
    private const string NewLanguage = "es";
    private const string ThirdLanguage = "de";
    private const string Terms = "terms-of-the-first-sign-up";
    private const string Privacy = "privacy-of-the-first-sign-up";
    private const string NewTerms = "terms-of-the-second-sign-up";
    private const string NewPrivacy = "privacy-of-the-second-sign-up";
    private const string Subject = "subject-of-the-test-1";

    private static readonly DateTimeOffset _createdAt = new(
            year: 2027,
            month: 3,
            day: 4,
            hour: 5,
            minute: 6,
            second: 7,
            offset: TimeSpan.Zero);

    private static readonly DateTimeOffset _later = _createdAt + TimeSpan.FromHours(hours: 1);

    private static readonly TimeSpan _oneMinute = TimeSpan.FromMinutes(minutes: 1);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    /// <summary>Gives the lines of the tries to change an account that were not stored.</summary>
    private static LoggedEntry[] BeatenLines(EveryLogEntry logs)
    {
        return [.. logs.Entries.Where(predicate: entry => entry.EventId == DalLog.AccountWriteBeatenEventId)];
    }

    private static ResumeApiFactory CreateFactory(
            WriteSeam? seam = null,
            EveryLogEntry? logs = null,
            FailingInsertInterceptor? failing = null)
    {
        var clock = new TestClock(now: _createdAt);
        WriteSeam held = seam ?? new WriteSeam();
        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton<TimeProvider>(implementationInstance: clock);
            held.AddTo(services: services);
            failing?.AddTo(services: services);
            if (logs is not null)
            {
                services.AddSingleton<ILoggerProvider>(implementationInstance: logs);
            }
        });
    }

    private static AccountConsentDto[] Documents(string terms, string privacy)
    {
        return
        [
            new AccountConsentDto(kind: DocumentKind.Terms, version: terms),
            new AccountConsentDto(kind: DocumentKind.Privacy, version: privacy),
        ];
    }

    private static RestartSignUpDto Restart(Guid accountId, DateTimeOffset at, TimeSpan? mailInterval = null)
    {
        return new RestartSignUpDto(
                accountId: accountId,
                language: NewLanguage,
                consents: Documents(terms: NewTerms, privacy: NewPrivacy),
                createdAt: at,
                mailInterval: mailInterval ?? TimeSpan.Zero);
    }

    private static NewLinkedAccountDto Linked(string email, IReadOnlyList<AccountConsentDto>? consents = null)
    {
        return new NewLinkedAccountDto(
                id: Guid.CreateVersion7(timestamp: _later),
                email: email,
                language: NewLanguage,
                consents: consents ?? Documents(terms: NewTerms, privacy: NewPrivacy),
                createdAt: _later,
                loginProvider: AccountLoginProviders.Google,
                providerKey: Subject);
    }

    private static async Task<NewAccountDto> AddUnverifiedAsync(ResumeApiFactory factory, string email)
    {
        var account = new NewAccountDto(
                id: Guid.CreateVersion7(timestamp: _createdAt),
                email: email,
                password: TestAccounts.Password,
                language: Language,
                createdAt: _createdAt,
                consents: Documents(terms: Terms, privacy: Privacy));
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore store = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        (await store.CreateAsync(account: account, cancellationToken: Token)).ShouldBeTrue();
        return account;
    }

    private static async Task<bool> RestartAsync(ResumeApiFactory factory, RestartSignUpDto restart)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountRestartStore store = scope.ServiceProvider.GetRequiredService<IAccountRestartStore>();
        return await store.RestartSignUpAsync(restart: restart, cancellationToken: Token);
    }

    private static async Task<LinkedAccountOutcome> CreateLinkedAsync(
            IServiceProvider services,
            NewLinkedAccountDto account)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        IAccountRestartStore store = scope.ServiceProvider.GetRequiredService<IAccountRestartStore>();
        return await store.CreateLinkedAsync(account: account, cancellationToken: Token);
    }

    private static async Task VerifyThroughTheLinkAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore accounts = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        IAccountLinkStore links = scope.ServiceProvider.GetRequiredService<IAccountLinkStore>();
        string? token = await accounts.CreateEmailVerificationTokenAsync(
                accountId: accountId,
                cancellationToken: Token);
        LinkOutcome outcome = await links.ConfirmEmailAsync(
                accountId: accountId,
                token: token.ShouldNotBeNull(),
                cancellationToken: Token);
        outcome.ShouldBe(expected: LinkOutcome.Done);
    }

    private static async Task ChangeLanguageAsync(ResumeApiFactory factory, Guid accountId, string language)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore accounts = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        bool changed = await accounts.SetLanguageAsync(
                accountId: accountId,
                language: language,
                cancellationToken: Token);
        changed.ShouldBeTrue();
    }

    private static async Task<ResumeDbContext> CreateContextAsync(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        return await contexts.CreateDbContextAsync(cancellationToken: Token);
    }

    private static async Task MarkVerifiedAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        int changed = await context.Set<StoredAccount>()
                .Where(predicate: account => account.Id == accountId)
                .ExecuteUpdateAsync(
                        setPropertyCalls: setters => setters.SetProperty(
                                propertyExpression: account => account.EmailConfirmed,
                                valueExpression: true),
                        cancellationToken: Token);
        changed.ShouldBe(expected: 1);
    }

    private static async Task AddLinkAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        context.Add(entity: new IdentityUserLogin<Guid>
        {
            LoginProvider = AccountLoginProviders.Google,
            ProviderKey = Subject,
            UserId = accountId,
        });
        await context.SaveChangesAsync(cancellationToken: Token);
    }

    private static async Task<StoredAccount> ReadAccountAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        return await context.Set<StoredAccount>()
                .AsNoTracking()
                .SingleAsync(predicate: account => account.Id == accountId, cancellationToken: Token);
    }

    private static async Task<TEntity[]> ReadAsync<TEntity>(ResumeApiFactory factory)
            where TEntity : class
    {
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        return await context.Set<TEntity>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }

    /// <summary>
    /// Counts the rows of the tables an account has rows in: accounts, consents, queued e-mails, mail stamps
    /// and links, in this order.
    /// </summary>
    private static async Task<int[]> CountRowsAsync(ResumeApiFactory factory)
    {
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        return
        [
            await context.Set<StoredAccount>().CountAsync(cancellationToken: Token),
            await context.Set<AccountConsent>().CountAsync(cancellationToken: Token),
            await context.Set<OutboxMessage>().CountAsync(cancellationToken: Token),
            await context.Set<AccountMailStamp>().CountAsync(cancellationToken: Token),
            await context.Set<IdentityUserLogin<Guid>>().CountAsync(cancellationToken: Token),
        ];
    }

    private static void ShouldBeSameRow(StoredAccount before, StoredAccount after)
    {
        after.Id.ShouldBe(expected: before.Id);
        after.Email.ShouldBe(expected: before.Email);
        after.EmailConfirmed.ShouldBe(expected: before.EmailConfirmed);
        after.PasswordHash.ShouldBe(expected: before.PasswordHash);
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        after.ConcurrencyStamp.ShouldBe(expected: before.ConcurrencyStamp);
        after.Language.ShouldBe(expected: before.Language);
    }

    private static void ShouldBeFirstConsents(AccountConsent[] consents, Guid accountId)
    {
        ShouldBeConsents(consents: consents, accountId: accountId, versions: [Terms, Privacy], acceptedAt: _createdAt);
    }

    private static void ShouldBeNewConsents(AccountConsent[] consents, Guid accountId)
    {
        ShouldBeConsents(
                consents: consents,
                accountId: accountId,
                versions: [NewTerms, NewPrivacy],
                acceptedAt: _later);
    }

    /// <summary>
    /// Asserts that the rows are the two consents of one account, the terms and the privacy policy with the
    /// given two version names in this order, both accepted at the given time.
    /// </summary>
    private static void ShouldBeConsents(
            AccountConsent[] consents,
            Guid accountId,
            string[] versions,
            DateTimeOffset acceptedAt)
    {
        consents.Length.ShouldBe(expected: 2);
        consents.ShouldAllBe(elementPredicate: row => row.AccountId == accountId && row.AcceptedAt == acceptedAt);
        consents.Single(predicate: row => row.Kind == DocumentKind.Terms).Version.ShouldBe(expected: versions[0]);
        consents.Single(predicate: row => row.Kind == DocumentKind.Privacy).Version.ShouldBe(expected: versions[1]);
    }

    private static void ShouldBeVerificationMail(OutboxMessage message, Guid accountId, DateTimeOffset queuedAt)
    {
        message.AccountId.ShouldBe(expected: accountId);
        message.Kind.ShouldBe(expected: MailKind.VerifyEmail);
        message.Language.ShouldBe(expected: NewLanguage);
        message.State.ShouldBe(expected: OutboxState.Pending);
        message.CreatedAt.ShouldBe(expected: queuedAt);
        message.DueAt.ShouldBe(expected: queuedAt);
        message.Attempts.ShouldBe(expected: 0);
        message.Id.Version.ShouldBe(expected: 7);
    }
}
