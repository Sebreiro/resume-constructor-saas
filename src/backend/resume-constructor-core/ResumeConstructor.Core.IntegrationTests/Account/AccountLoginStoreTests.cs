using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs at the login port of the data access layer, on the real host: a test opens a scope on the services of
/// its host, as a request does, asks the port, and reads the tables of the host's own database file. The port
/// finds an account by a link, tells the ways into an account, and adds and removes a link. A link that a test
/// needs before it asks the port is a stored row, written through a context of the host. A test that needs two
/// calls at the same moment holds each at the start of its write until both have read the account.
/// </summary>
public sealed class AccountLoginStoreTests
{
    /// <summary>
    /// A stored link finds its account by the provider name and the subject, and the answer holds the id, the
    /// address, the verified flag and the language of the account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task FindByLoginAsync_LinkedSubject_ReturnsTheAccount()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: true);
        _ = await AddAccountAsync(factory: factory, email: OtherEmail, withPassword: true);
        await AddLinkAsync(factory: factory, accountId: accountId);

        AccountDto? found = await FindAsync(factory: factory, provider: Provider, subject: Subject);

        found.ShouldNotBeNull();
        found.Id.ShouldBe(expected: accountId);
        found.Email.ShouldBe(expected: Email);
        found.EmailVerified.ShouldBeTrue();
        found.Language.ShouldBe(expected: TestAccounts.Language);
    }

    /// <summary>
    /// A subject is compared exactly, as the provider sent it, and together with the provider name: a subject
    /// that no link has, the subject of a link in another letter case or with a blank after it, and the subject
    /// of a link under another provider name find nothing.
    /// </summary>
    /// <param name="provider">The provider name of the call.</param>
    /// <param name="subject">The subject of the call.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(Provider, OtherSubject)]
    [InlineData(Provider, "SUBJECT-OF-THE-TEST-1")]
    [InlineData(Provider, Subject + " ")]
    [InlineData(OtherProvider, Subject)]
    public async Task FindByLoginAsync_UnknownSubject_ReturnsNull(string provider, string subject)
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: true);
        await AddLinkAsync(factory: factory, accountId: accountId);

        AccountDto? found = await FindAsync(factory: factory, provider: provider, subject: subject);

        found.ShouldBeNull();
    }

    /// <summary>
    /// An e-mail address is never a key: the address of an account, given as the subject, finds nothing, as it
    /// was stored and in the form Identity normalizes it to, also for an account that has a link.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task FindByLoginAsync_AddressOfAnAccountAsTheSubject_ReturnsNull()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: true);
        await AddLinkAsync(factory: factory, accountId: accountId);
        StoredAccount stored = await ReadAccountAsync(factory: factory, accountId: accountId);

        AccountDto? byAddress = await FindAsync(factory: factory, provider: Provider, subject: Email);
        AccountDto? byNormalizedAddress = await FindAsync(
                factory: factory,
                provider: Provider,
                subject: stored.NormalizedEmail.ShouldNotBeNull());

        byAddress.ShouldBeNull();
        byNormalizedAddress.ShouldBeNull();
    }

    /// <summary>
    /// The ways into an account are told as they are stored, for each of the four combinations of a password
    /// and a link of the provider that is asked for. A link of another provider, which every account of the
    /// test has, is not counted.
    /// </summary>
    /// <param name="hasPassword">Whether the account of the test has a password.</param>
    /// <param name="hasLogin">Whether the account of the test has a link of the provider that is asked for.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task GetSignInMethodsAsync_EachCombination_TellsPasswordAndLink(bool hasPassword, bool hasLogin)
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: hasPassword);
        await AddLinkAsync(factory: factory, accountId: accountId, provider: OtherProvider, subject: OtherSubject);
        if (hasLogin)
        {
            await AddLinkAsync(factory: factory, accountId: accountId);
        }

        SignInMethodsDto? methods = await AskAsync(
                factory: factory,
                question: store => store.GetSignInMethodsAsync(
                        accountId: accountId,
                        provider: Provider,
                        cancellationToken: Token));

        methods.ShouldNotBeNull();
        methods.HasPassword.ShouldBe(expected: hasPassword);
        methods.HasLogin.ShouldBe(expected: hasLogin);
    }

    /// <summary>An id that has no account has no ways in to tell, also on a host that has an account.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetSignInMethodsAsync_MissingAccount_ReturnsNull()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: true);
        await AddLinkAsync(factory: factory, accountId: accountId);

        SignInMethodsDto? methods = await AskAsync(
                factory: factory,
                question: store => store.GetSignInMethodsAsync(
                        accountId: Guid.NewGuid(),
                        provider: Provider,
                        cancellationToken: Token));

        methods.ShouldBeNull();
    }

    /// <summary>
    /// A new link is stored as one row with the provider name, the subject and the account id, and the account
    /// gets a new security stamp: the answer is done with a stamp that differs from the old one and equals the
    /// stored one. The password of the account stays.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddLoginAsync_NewLink_StoresTheRowAndReturnsANewStamp()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: true);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: accountId);

        LoginChangeResultDto result = await AddLoginAsync(factory: factory, accountId: accountId, subject: Subject);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);

        result.Outcome.ShouldBe(expected: LoginChangeOutcome.Done);
        result.SecurityStamp.ShouldNotBeNullOrWhiteSpace();
        result.SecurityStamp.ShouldNotBe(expected: before.SecurityStamp, comparer: StringComparer.Ordinal);
        result.SecurityStamp.ShouldBe(expected: after.SecurityStamp);
        after.PasswordHash.ShouldBe(expected: before.PasswordHash);
        IdentityUserLogin<Guid> link = (await ReadLinksAsync(factory: factory)).ShouldHaveSingleItem();
        link.LoginProvider.ShouldBe(expected: Provider);
        link.ProviderKey.ShouldBe(expected: Subject);
        link.UserId.ShouldBe(expected: accountId);
    }

    /// <summary>
    /// An account that has a link of the provider gets no second one: another subject and the same subject again
    /// are both answered "already linked", with no stamp, and the stored link and the security stamp of the
    /// account stay as they were.
    /// </summary>
    /// <param name="subject">The subject of the second call.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(OtherSubject)]
    [InlineData(Subject)]
    public async Task AddLoginAsync_AccountThatHasALink_AnswersAlreadyLinked(string subject)
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: true);
        await AddLinkAsync(factory: factory, accountId: accountId);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: accountId);

        LoginChangeResultDto result = await AddLoginAsync(factory: factory, accountId: accountId, subject: subject);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);

        result.Outcome.ShouldBe(expected: LoginChangeOutcome.AlreadyLinked);
        result.SecurityStamp.ShouldBeNull();
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        (await ReadLinksAsync(factory: factory)).ShouldHaveSingleItem().ProviderKey.ShouldBe(expected: Subject);
    }

    /// <summary>
    /// A subject that another account holds is answered "key in use", with no stamp: the link stays with the
    /// account that holds it, and the security stamps of both accounts stay as they were.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddLoginAsync_SubjectOfAnotherAccount_AnswersKeyInUse()
    {
        await using var factory = new ResumeApiFactory();
        Guid holder = await AddAccountAsync(factory: factory, email: Email, withPassword: true);
        Guid other = await AddAccountAsync(factory: factory, email: OtherEmail, withPassword: true);
        await AddLinkAsync(factory: factory, accountId: holder);
        StoredAccount holderBefore = await ReadAccountAsync(factory: factory, accountId: holder);
        StoredAccount otherBefore = await ReadAccountAsync(factory: factory, accountId: other);

        LoginChangeResultDto result = await AddLoginAsync(factory: factory, accountId: other, subject: Subject);
        StoredAccount holderAfter = await ReadAccountAsync(factory: factory, accountId: holder);
        StoredAccount otherAfter = await ReadAccountAsync(factory: factory, accountId: other);

        result.Outcome.ShouldBe(expected: LoginChangeOutcome.KeyInUse);
        result.SecurityStamp.ShouldBeNull();
        holderAfter.SecurityStamp.ShouldBe(expected: holderBefore.SecurityStamp);
        otherAfter.SecurityStamp.ShouldBe(expected: otherBefore.SecurityStamp);
        (await ReadLinksAsync(factory: factory)).ShouldHaveSingleItem().UserId.ShouldBe(expected: holder);
    }

    /// <summary>An id that has no account is answered "account missing", and no link is stored.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddLoginAsync_MissingAccount_AnswersAccountMissing()
    {
        await using var factory = new ResumeApiFactory();
        _ = await AddAccountAsync(factory: factory, email: Email, withPassword: true);

        LoginChangeResultDto result = await AddLoginAsync(
                factory: factory,
                accountId: Guid.NewGuid(),
                subject: Subject);

        result.Outcome.ShouldBe(expected: LoginChangeOutcome.AccountMissing);
        result.SecurityStamp.ShouldBeNull();
        (await ReadLinksAsync(factory: factory)).ShouldBeEmpty();
    }

    /// <summary>
    /// Two links for one account at the same moment, each with a subject of its own, store one link: one call
    /// is done and the other is answered "already linked", none throws, and the stored link and the stored
    /// stamp are those of the call that was done. Each call is held at the start of its write until both have
    /// read the account and found no link, so the second one writes on what it read before the first one wrote.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddLoginAsync_TwoSubjectsAtOnceForOneAccount_StoresOneLink()
    {
        var seam = new WriteSeam();
        var gate = new PairGate();
        await using ResumeApiFactory factory = CreateFactory(seam: seam);
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: false);
        seam.BeforeWrite = gate.PassAsync;

        LoginChangeResultDto[] results = await Task.WhenAll(
                Task.Run(
                        function: () => AddLoginAsync(factory: factory, accountId: accountId, subject: Subject),
                        cancellationToken: Token),
                Task.Run(
                        function: () => AddLoginAsync(factory: factory, accountId: accountId, subject: OtherSubject),
                        cancellationToken: Token));
        seam.BeforeWrite = null;
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);

        LoginChangeOutcome[] outcomes = [.. results.Select(selector: result => result.Outcome)];
        outcomes.ShouldBe(expected: [LoginChangeOutcome.Done, LoginChangeOutcome.AlreadyLinked], ignoreOrder: true);
        bool firstWasDone = results[0].Outcome == LoginChangeOutcome.Done;
        LoginChangeResultDto done = firstWasDone ? results[0] : results[1];
        IdentityUserLogin<Guid> link = (await ReadLinksAsync(factory: factory)).ShouldHaveSingleItem();
        link.ProviderKey.ShouldBe(expected: firstWasDone ? Subject : OtherSubject);
        done.SecurityStamp.ShouldBe(expected: after.SecurityStamp);
    }

    /// <summary>
    /// A link that the database refuses because the account got a link of the provider after the call had read
    /// it is answered "already linked" and not as an error: a link is stored for the account, without a change
    /// of the account row, at the moment the call starts its write, so the unique index refuses the second one.
    /// The stored link stays, and the security stamp of the account stays as it was.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddLoginAsync_LinkStoredAfterTheAccountWasRead_AnswersAlreadyLinked()
    {
        var seam = new WriteSeam();
        await using ResumeApiFactory factory = CreateFactory(seam: seam);
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: false);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: accountId);
        seam.BeforeWrite = () =>
        {
            seam.BeforeWrite = null;
            return AddLinkAsync(factory: factory, accountId: accountId);
        };

        LoginChangeResultDto result = await AddLoginAsync(
                factory: factory,
                accountId: accountId,
                subject: OtherSubject);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);

        result.Outcome.ShouldBe(expected: LoginChangeOutcome.AlreadyLinked);
        result.SecurityStamp.ShouldBeNull();
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        (await ReadLinksAsync(factory: factory)).ShouldHaveSingleItem().ProviderKey.ShouldBe(expected: Subject);
    }

    /// <summary>
    /// A password reset that commits after the call has read the account, and before it writes, wins: the call
    /// is answered "session outdated", with no stamp, and stores no link. The reset is made at the moment the
    /// call starts its write, so the stamp was still the one of the account when the call compared it first.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddLoginAsync_ResetAfterTheAccountWasRead_AnswersSessionOutdated()
    {
        var seam = new WriteSeam();
        await using ResumeApiFactory factory = CreateFactory(seam: seam);
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: true);
        seam.BeforeWrite = () =>
        {
            seam.BeforeWrite = null;
            return ResetPasswordAsync(factory: factory, accountId: accountId);
        };

        LoginChangeResultDto result = await AddLoginAsync(factory: factory, accountId: accountId, subject: Subject);

        result.Outcome.ShouldBe(expected: LoginChangeOutcome.SessionOutdated);
        result.SecurityStamp.ShouldBeNull();
        (await ReadLinksAsync(factory: factory)).ShouldBeEmpty();
    }

    /// <summary>
    /// A try that the database refuses leaves one line, at <c>Information</c>, with its number and the result code of
    /// the engine. The line holds neither the account nor the address, the subject or the security stamp.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddLoginAsync_TryRefusedByTheDatabase_WritesOneLineWithTheCode()
    {
        using var logs = new EveryLogEntry();
        var seam = new WriteSeam();
        await using ResumeApiFactory factory = CreateFactory(seam: seam, logs: logs);
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: false);
        string stamp = await TestAccounts.SecurityStampOfAsync(factory: factory, accountId: accountId);
        seam.BeforeWrite = () =>
        {
            seam.BeforeWrite = null;
            return AddLinkAsync(factory: factory, accountId: accountId);
        };

        await AddLoginAsync(factory: factory, accountId: accountId, subject: OtherSubject, securityStamp: stamp);

        LoggedEntry line = BeatenLines(logs: logs).ShouldHaveSingleItem();
        line.Category.ShouldBe(expected: typeof(AccountLoginStore).FullName);
        line.Level.ShouldBe(expected: LogLevel.Information);
        line.Text.ShouldContain(expected: "The try 1 to change an account was not stored: SqliteException 2067");
        EveryLogEntry.ShouldHoldNone(
                entries: [line],
                secrets:
                [
                    new LoggedSecret(name: "the account", value: accountId.ToString(), ignoresCase: true),
                    new LoggedSecret(name: "the address", value: Email, ignoresCase: true),
                    new LoggedSecret(name: "the stored subject", value: Subject),
                    new LoggedSecret(name: "the refused subject", value: OtherSubject),
                    new LoggedSecret(name: "the security stamp", value: stamp),
                ]);
    }

    /// <summary>
    /// Five tries that end in different ways leave five lines, each with its number and its own cause: four times the
    /// insert fails, and the last time another request changes the account. The exception names the conflict, as
    /// before, and holds the last error of the database as its inner one.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddLoginAsync_FourFailuresAndAConflict_NamesEveryCause()
    {
        using var logs = new EveryLogEntry();
        var seam = new WriteSeam();
        var failing = new FailingInsertInterceptor(table: "account_login", failures: 4);
        await using ResumeApiFactory factory = CreateFactory(seam: seam, logs: logs, failing: failing);
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: false);
        string stamp = await TestAccounts.SecurityStampOfAsync(factory: factory, accountId: accountId);
        int writes = 0;
        seam.BeforeWrite = () =>
        {
            writes++;
            if (writes < 5)
            {
                return Task.CompletedTask;
            }

            seam.BeforeWrite = null;
            return ChangeLanguageAsync(factory: factory, accountId: accountId);
        };

        InvalidOperationException error = await Should.ThrowAsync<InvalidOperationException>(
                actual: () => AddLoginAsync(
                        factory: factory,
                        accountId: accountId,
                        subject: Subject,
                        securityStamp: stamp));

        error.Message.ShouldContain(expected: "ConcurrencyFailure");
        error.InnerException.ShouldBeOfType<DbUpdateException>();
        string[] causes = [.. BeatenLines(logs: logs).Select(selector: line => line.Text.Split(separator: " | ")[1])];
        causes.ShouldBe(expected:
        [
            .. Enumerable.Range(start: 1, count: 4).Select(selector: attempt =>
                    $"The try {attempt} to change an account was not stored: InvalidOperationException"),
            "The try 5 to change an account was not stored: ConcurrencyFailure",
        ]);
    }

    /// <summary>
    /// The link of an account that has a password is removed: the row is gone, the answer is done with a stamp
    /// that differs from the old one and equals the stored one, and the password of the account stays.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RemoveLoginAsync_AccountWithAPassword_RemovesTheRowAndReturnsANewStamp()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: true);
        await AddLinkAsync(factory: factory, accountId: accountId);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: accountId);

        LoginChangeResultDto result = await RemoveLoginAsync(factory: factory, accountId: accountId);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);

        result.Outcome.ShouldBe(expected: LoginChangeOutcome.Done);
        result.SecurityStamp.ShouldNotBeNullOrWhiteSpace();
        result.SecurityStamp.ShouldNotBe(expected: before.SecurityStamp, comparer: StringComparer.Ordinal);
        result.SecurityStamp.ShouldBe(expected: after.SecurityStamp);
        after.PasswordHash.ShouldBe(expected: before.PasswordHash);
        (await ReadLinksAsync(factory: factory)).ShouldBeEmpty();
    }

    /// <summary>
    /// An account that has no link of the provider is answered "not linked", with no stamp, also when it has a
    /// link of another provider: that link and the security stamp of the account stay as they were. An id that
    /// has no account is answered "account missing".
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RemoveLoginAsync_NoLink_AnswersNotLinked()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: true);
        await AddLinkAsync(factory: factory, accountId: accountId, provider: OtherProvider, subject: Subject);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: accountId);

        LoginChangeResultDto result = await RemoveLoginAsync(factory: factory, accountId: accountId);
        LoginChangeResultDto ofNobody = await RemoveLoginAsync(factory: factory, accountId: Guid.NewGuid());
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);

        result.Outcome.ShouldBe(expected: LoginChangeOutcome.NotLinked);
        result.SecurityStamp.ShouldBeNull();
        ofNobody.Outcome.ShouldBe(expected: LoginChangeOutcome.AccountMissing);
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        (await ReadLinksAsync(factory: factory)).ShouldHaveSingleItem().LoginProvider.ShouldBe(expected: OtherProvider);
    }

    /// <summary>
    /// The link of an account that has no password is its only way in and is not removed: the answer is "would
    /// leave no way in", with no stamp, and the row and the security stamp of the account stay as they were.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RemoveLoginAsync_OnlyWayIn_AnswersWouldLeaveNoWayInAndKeepsTheRow()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: false);
        await AddLinkAsync(factory: factory, accountId: accountId);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: accountId);

        LoginChangeResultDto result = await RemoveLoginAsync(factory: factory, accountId: accountId);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);

        result.Outcome.ShouldBe(expected: LoginChangeOutcome.WouldLeaveNoWayIn);
        result.SecurityStamp.ShouldBeNull();
        before.PasswordHash.ShouldBeNull();
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        (await ReadLinksAsync(factory: factory)).ShouldHaveSingleItem().UserId.ShouldBe(expected: accountId);
    }

    private const string Email = "ada.lovelace@example.test";
    private const string OtherEmail = "alan.turing@example.test";
    private const string Provider = AccountLoginProviders.Google;
    private const string OtherProvider = "ProviderOfTheTest";
    private const string Subject = "subject-of-the-test-1";
    private const string OtherSubject = "subject-of-the-test-2";
    private const string NewPassword = "New-Password-No-003";

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static ResumeApiFactory CreateFactory(
            WriteSeam seam,
            EveryLogEntry? logs = null,
            FailingInsertInterceptor? failing = null)
    {
        return new ResumeApiFactory(testServices: services =>
        {
            seam.AddTo(services: services);
            failing?.AddTo(services: services);
            if (logs is not null)
            {
                services.AddSingleton<ILoggerProvider>(implementationInstance: logs);
            }
        });
    }

    /// <summary>Gives the lines of the tries to change an account that were not stored.</summary>
    private static LoggedEntry[] BeatenLines(EveryLogEntry logs)
    {
        return [.. logs.Entries.Where(predicate: entry => entry.EventId == DalLog.AccountWriteBeatenEventId)];
    }

    private static async Task ChangeLanguageAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        bool changed = await scope.ServiceProvider.GetRequiredService<IAccountStore>()
                .SetLanguageAsync(accountId: accountId, language: "de", cancellationToken: Token);
        changed.ShouldBeTrue();
    }

    private static async Task<Guid> AddAccountAsync(ResumeApiFactory factory, string email, bool withPassword)
    {
        if (!withPassword)
        {
            return await TestAccounts.AddStoredAsync(factory: factory, email: email);
        }

        using HttpClient client = factory.CreateClient();
        return await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: email);
    }

    private static async Task<ResumeDbContext> CreateContextAsync(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        return await contexts.CreateDbContextAsync(cancellationToken: Token);
    }

    private static async Task AddLinkAsync(
            ResumeApiFactory factory,
            Guid accountId,
            string provider = Provider,
            string subject = Subject)
    {
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        context.Add(entity: new IdentityUserLogin<Guid>
        {
            LoginProvider = provider,
            ProviderKey = subject,
            UserId = accountId,
        });
        await context.SaveChangesAsync(cancellationToken: Token);
    }

    private static async Task<TAnswer> AskAsync<TAnswer>(
            ResumeApiFactory factory,
            Func<IAccountLoginStore, Task<TAnswer>> question)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        return await question(scope.ServiceProvider.GetRequiredService<IAccountLoginStore>());
    }

    private static async Task<AccountDto?> FindAsync(ResumeApiFactory factory, string provider, string subject)
    {
        return await AskAsync(
                factory: factory,
                question: store => store.FindByLoginAsync(
                        provider: provider,
                        providerKey: subject,
                        cancellationToken: Token));
    }

    private static async Task<LoginChangeResultDto> AddLoginAsync(
            ResumeApiFactory factory,
            Guid accountId,
            string subject,
            string? securityStamp = null)
    {
        string stamp = securityStamp
                ?? await TestAccounts.SecurityStampOfAsync(factory: factory, accountId: accountId);
        return await AskAsync(
                factory: factory,
                question: store => store.AddLoginAsync(
                        accountId: accountId,
                        provider: Provider,
                        providerKey: subject,
                        securityStamp: stamp,
                        cancellationToken: Token));
    }

    private static async Task<LoginChangeResultDto> RemoveLoginAsync(
            ResumeApiFactory factory,
            Guid accountId,
            string? securityStamp = null)
    {
        string stamp = securityStamp
                ?? await TestAccounts.SecurityStampOfAsync(factory: factory, accountId: accountId);
        return await AskAsync(
                factory: factory,
                question: store => store.RemoveLoginAsync(
                        accountId: accountId,
                        provider: Provider,
                        securityStamp: stamp,
                        cancellationToken: Token));
    }

    private static async Task ResetPasswordAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore accounts = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        IAccountLinkStore links = scope.ServiceProvider.GetRequiredService<IAccountLinkStore>();
        string? token = await accounts.CreatePasswordResetTokenAsync(accountId: accountId, cancellationToken: Token);
        LinkOutcome outcome = await links.ResetPasswordAsync(
                accountId: accountId,
                token: token.ShouldNotBeNull(),
                newPassword: NewPassword,
                cancellationToken: Token);
        outcome.ShouldBe(expected: LinkOutcome.Done);
    }

    private static async Task<StoredAccount> ReadAccountAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        return await context.Set<StoredAccount>()
                .AsNoTracking()
                .SingleAsync(predicate: account => account.Id == accountId, cancellationToken: Token);
    }

    private static async Task<IdentityUserLogin<Guid>[]> ReadLinksAsync(ResumeApiFactory factory)
    {
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        return await context.Set<IdentityUserLogin<Guid>>().AsNoTracking().ToArrayAsync(cancellationToken: Token);
    }
}
