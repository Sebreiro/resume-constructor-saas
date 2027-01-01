using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs of the password as a way into an account, at the login port of the data access layer, on the real
/// host: a password is added to an account that has none and removed from an account that has a link, each with
/// a new security stamp, and no removal leaves an account without a way in, also when the password and the link
/// are removed at the same moment. A test opens a scope on the services of its host, as a request does, and
/// reads the tables of the host's own database file. A link that a test needs is a stored row, written through
/// a context of the host.
/// </summary>
public sealed class AccountPasswordStoreTests
{
    /// <summary>
    /// An account that has no password gets one: the answer is done with a stamp that differs from the old one
    /// and equals the stored one, a hash is stored, and afterwards the sign-in port accepts that password, with
    /// the new stamp, and rejects another one.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddPasswordAsync_AccountWithoutAHash_StoresAHashAndReturnsANewStamp()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: false);
        await AddLinkAsync(factory: factory, accountId: accountId);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: accountId);

        LoginChangeResultDto result = await AddPasswordAsync(factory: factory, accountId: accountId);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);
        PasswordCheckResultDto right = await CheckAsync(factory: factory, password: NewPassword);
        PasswordCheckResultDto wrong = await CheckAsync(factory: factory, password: TestAccounts.Password);

        before.PasswordHash.ShouldBeNull();
        result.Outcome.ShouldBe(expected: LoginChangeOutcome.Done);
        result.SecurityStamp.ShouldNotBeNullOrWhiteSpace();
        result.SecurityStamp.ShouldNotBe(expected: before.SecurityStamp, comparer: StringComparer.Ordinal);
        result.SecurityStamp.ShouldBe(expected: after.SecurityStamp);
        after.PasswordHash.ShouldNotBeNullOrWhiteSpace();
        right.Outcome.ShouldBe(expected: PasswordCheckOutcome.Accepted);
        right.SecurityStamp.ShouldBe(expected: after.SecurityStamp);
        wrong.Outcome.ShouldBe(expected: PasswordCheckOutcome.Rejected);
    }

    /// <summary>
    /// An account that has a password keeps it: the answer is "password already set", with no stamp, the hash
    /// and the security stamp stay as they were, and the sign-in port still accepts the old password and
    /// rejects the one that was not stored.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddPasswordAsync_AccountWithAHash_AnswersPasswordAlreadySetAndKeepsTheHash()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: true);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: accountId);

        LoginChangeResultDto result = await AddPasswordAsync(factory: factory, accountId: accountId);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);
        PasswordCheckResultDto old = await CheckAsync(factory: factory, password: TestAccounts.Password);
        PasswordCheckResultDto notStored = await CheckAsync(factory: factory, password: NewPassword);

        result.Outcome.ShouldBe(expected: LoginChangeOutcome.PasswordAlreadySet);
        result.SecurityStamp.ShouldBeNull();
        after.PasswordHash.ShouldBe(expected: before.PasswordHash);
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        old.Outcome.ShouldBe(expected: PasswordCheckOutcome.Accepted);
        notStored.Outcome.ShouldBe(expected: PasswordCheckOutcome.Rejected);
    }

    /// <summary>An id that has no account is answered "account missing", for the add and for the removal.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddPasswordAsync_MissingAccount_AnswersAccountMissing()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: false);
        var unknownId = Guid.NewGuid();

        LoginChangeResultDto added = await AddPasswordAsync(factory: factory, accountId: unknownId);
        LoginChangeResultDto removed = await RemovePasswordAsync(factory: factory, accountId: unknownId);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);

        added.Outcome.ShouldBe(expected: LoginChangeOutcome.AccountMissing);
        added.SecurityStamp.ShouldBeNull();
        removed.Outcome.ShouldBe(expected: LoginChangeOutcome.AccountMissing);
        after.PasswordHash.ShouldBeNull();
    }

    /// <summary>
    /// A password that Identity refuses makes the call throw, with the error codes of Identity in the message
    /// and nothing of the account or the password, and stores nothing: the account has no hash and its old
    /// security stamp. The scope stays usable: the next call in it stores a password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task AddPasswordAsync_PasswordIdentityRefuses_ThrowsAndStoresNothing()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: false);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: accountId);
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountLoginStore store = scope.ServiceProvider.GetRequiredService<IAccountLoginStore>();

        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(
                actual: () => store.AddPasswordAsync(
                        accountId: accountId,
                        password: string.Empty,
                        securityStamp: before.SecurityStamp.ShouldNotBeNull(),
                        cancellationToken: Token));
        StoredAccount afterRefusal = await ReadAccountAsync(factory: factory, accountId: accountId);
        LoginChangeResultDto next = await store.AddPasswordAsync(
                accountId: accountId,
                password: NewPassword,
                securityStamp: before.SecurityStamp.ShouldNotBeNull(),
                cancellationToken: Token);

        exception.Message.ShouldBe(
                expected: "Identity did not store the password of the account: "
                        + "PasswordTooShort, PasswordRequiresUniqueChars.");
        afterRefusal.PasswordHash.ShouldBeNull();
        afterRefusal.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        next.Outcome.ShouldBe(expected: LoginChangeOutcome.Done);
    }

    /// <summary>
    /// The password of an account that has a link is removed: the answer is done with a stamp that differs from
    /// the old one and equals the stored one, no hash is stored, the link stays, and the sign-in port rejects
    /// the password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RemovePasswordAsync_AccountWithALink_RemovesTheHashAndReturnsANewStamp()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: true);
        await AddLinkAsync(factory: factory, accountId: accountId);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: accountId);

        LoginChangeResultDto result = await RemovePasswordAsync(factory: factory, accountId: accountId);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);
        PasswordCheckResultDto check = await CheckAsync(factory: factory, password: TestAccounts.Password);

        before.PasswordHash.ShouldNotBeNullOrWhiteSpace();
        result.Outcome.ShouldBe(expected: LoginChangeOutcome.Done);
        result.SecurityStamp.ShouldNotBeNullOrWhiteSpace();
        result.SecurityStamp.ShouldNotBe(expected: before.SecurityStamp, comparer: StringComparer.Ordinal);
        result.SecurityStamp.ShouldBe(expected: after.SecurityStamp);
        after.PasswordHash.ShouldBeNull();
        (await ReadLinksAsync(factory: factory)).ShouldHaveSingleItem().UserId.ShouldBe(expected: accountId);
        check.Outcome.ShouldBe(expected: PasswordCheckOutcome.Rejected);
    }

    /// <summary>
    /// An account that has no password is answered "password not set", with no stamp, and its link and its
    /// security stamp stay as they were.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RemovePasswordAsync_NoHash_AnswersPasswordNotSet()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: false);
        await AddLinkAsync(factory: factory, accountId: accountId);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: accountId);

        LoginChangeResultDto result = await RemovePasswordAsync(factory: factory, accountId: accountId);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);

        result.Outcome.ShouldBe(expected: LoginChangeOutcome.PasswordNotSet);
        result.SecurityStamp.ShouldBeNull();
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        (await ReadLinksAsync(factory: factory)).ShouldHaveSingleItem().UserId.ShouldBe(expected: accountId);
    }

    /// <summary>
    /// The password of an account that has no link of Google is its only way in and is not removed: the answer
    /// is "would leave no way in", with no stamp, the hash and the security stamp stay as they were, and the
    /// sign-in port still accepts the password. A link of another provider, which the account of the test has,
    /// is not counted as a way in.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RemovePasswordAsync_OnlyWayIn_AnswersWouldLeaveNoWayInAndKeepsTheHash()
    {
        await using var factory = new ResumeApiFactory();
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: true);
        await AddLinkAsync(factory: factory, accountId: accountId, provider: OtherProvider);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: accountId);

        LoginChangeResultDto result = await RemovePasswordAsync(factory: factory, accountId: accountId);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);
        PasswordCheckResultDto check = await CheckAsync(factory: factory, password: TestAccounts.Password);

        result.Outcome.ShouldBe(expected: LoginChangeOutcome.WouldLeaveNoWayIn);
        result.SecurityStamp.ShouldBeNull();
        after.PasswordHash.ShouldBe(expected: before.PasswordHash);
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        check.Outcome.ShouldBe(expected: PasswordCheckOutcome.Accepted);
    }

    /// <summary>
    /// A change that is asked for with an outdated security stamp is answered "session outdated", with no
    /// stamp, and stores nothing: the hash, the link and the stamp of the account stay. This holds for a stamp
    /// that was outdated before the call, and for one that is renewed after the call has read the account and
    /// compared it, just before the change is stored.
    /// </summary>
    /// <param name="change">The change that is asked for.</param>
    /// <param name="renewedWhileItRuns">Whether the stamp is renewed during the call, and not before it.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(AddsThePassword, false)]
    [InlineData(AddsThePassword, true)]
    [InlineData(RemovesThePassword, false)]
    [InlineData(RemovesThePassword, true)]
    [InlineData(RemovesTheLink, false)]
    [InlineData(RemovesTheLink, true)]
    public async Task ChangeAWayIn_OutdatedStamp_AnswersSessionOutdatedAndStoresNothing(
            string change,
            bool renewedWhileItRuns)
    {
        var seam = new StoreSeam();
        await using ResumeApiFactory factory = CreateFactory(seam: seam);
        bool withPassword = !string.Equals(a: change, b: AddsThePassword, comparisonType: StringComparison.Ordinal);
        Guid accountId = await AddAccountAsync(factory: factory, email: Email, withPassword: withPassword);
        await AddLinkAsync(factory: factory, accountId: accountId);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: accountId);
        string stamp = before.SecurityStamp.ShouldNotBeNull();
        if (renewedWhileItRuns)
        {
            seam.BeforeStore = () =>
            {
                seam.BeforeStore = null;
                return RenewTheStampAsync(factory: factory, accountId: accountId);
            };
        }
        else
        {
            await RenewTheStampAsync(factory: factory, accountId: accountId);
        }

        LoginChangeResultDto result = await ChangeAsync(
                factory: factory,
                accountId: accountId,
                change: change,
                stamp: stamp);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);

        result.Outcome.ShouldBe(expected: LoginChangeOutcome.SessionOutdated);
        result.SecurityStamp.ShouldBeNull();
        after.PasswordHash.ShouldBe(expected: before.PasswordHash);
        after.SecurityStamp.ShouldNotBe(expected: stamp, comparer: StringComparer.Ordinal);
        (await ReadLinksAsync(factory: factory)).ShouldHaveSingleItem().UserId.ShouldBe(expected: accountId);
    }

    /// <summary>
    /// The password and the link of one account, removed at the same moment by two requests, leave one way in:
    /// one removal is done, the other is answered "would leave no way in", and none throws. It is repeated for
    /// several accounts, and each account has exactly one of the two ways in afterwards, with the security stamp
    /// of the removal that was done. A stand-in beside the user validator of the product holds each removal
    /// until both are about to store, so both have read the account with two ways in before either changes it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task RemoveBoth_AtOnceOnAnAccountWithBothWays_KeepsOne()
    {
        var seam = new StoreSeam();
        await using ResumeApiFactory factory = CreateFactory(seam: seam);
        for (int index = 0; index < AccountsOfTheRace; index++)
        {
            Guid accountId = await AddAccountAsync(
                    factory: factory,
                    email: $"account-{index}@example.test",
                    withPassword: true);
            await AddLinkAsync(factory: factory, accountId: accountId, subject: $"{Subject}-{index}");
            seam.BeforeStore = new PairGate().PassAsync;

            LoginChangeResultDto[] results = await Task.WhenAll(
                    Task.Run(
                            function: () => RemovePasswordAsync(factory: factory, accountId: accountId),
                            cancellationToken: Token),
                    Task.Run(
                            function: () => RemoveLoginAsync(factory: factory, accountId: accountId),
                            cancellationToken: Token));
            seam.BeforeStore = null;
            StoredAccount after = await ReadAccountAsync(factory: factory, accountId: accountId);
            IdentityUserLogin<Guid>[] links = await ReadLinksAsync(factory: factory);

            LoginChangeOutcome[] outcomes = [.. results.Select(selector: result => result.Outcome)];
            outcomes.ShouldBe(
                    expected: [LoginChangeOutcome.Done, LoginChangeOutcome.WouldLeaveNoWayIn],
                    ignoreOrder: true,
                    customMessage: $"account {index}");
            bool passwordWasRemoved = results[0].Outcome == LoginChangeOutcome.Done;
            bool hasLink = links.Any(predicate: link => link.UserId == accountId);
            (after.PasswordHash is null).ShouldBe(expected: passwordWasRemoved, customMessage: $"account {index}");
            hasLink.ShouldBe(expected: passwordWasRemoved, customMessage: $"account {index}");
            LoginChangeResultDto done = passwordWasRemoved ? results[0] : results[1];
            done.SecurityStamp.ShouldBe(expected: after.SecurityStamp, customMessage: $"account {index}");
        }
    }

    private const string Email = "ada.lovelace@example.test";
    private const string NewPassword = "New-Password-No-003";
    private const string Provider = AccountLoginProviders.Google;
    private const string OtherProvider = "ProviderOfTheTest";
    private const string Subject = "subject-of-the-test";
    private const string AddsThePassword = "adds the password";
    private const string RemovesThePassword = "removes the password";
    private const string RemovesTheLink = "removes the link";
    private const int AccountsOfTheRace = 5;
    private const int Pair = 2;

    private static readonly TimeSpan _gateTimeout = TimeSpan.FromSeconds(seconds: 10);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static ResumeApiFactory CreateFactory(StoreSeam seam)
    {
        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton(implementationInstance: seam);
            services.AddScoped<IUserValidator<StoredAccount>, HeldUserValidator>();
        });
    }

    private static async Task<ResumeDbContext> CreateContextAsync(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        return await contexts.CreateDbContextAsync(cancellationToken: Token);
    }

    private static async Task<Guid> AddAccountAsync(ResumeApiFactory factory, string email, bool withPassword)
    {
        if (withPassword)
        {
            using HttpClient client = factory.CreateClient();
            return await TestAccounts.CreateVerifiedAsync(factory: factory, client: client, email: email);
        }

        Guid accountId = await TestAccounts.AddStoredAsync(factory: factory, email: email);
        await using ResumeDbContext context = await CreateContextAsync(factory: factory);
        int changed = await context.Set<StoredAccount>()
                .Where(predicate: account => account.Id == accountId)
                .ExecuteUpdateAsync(
                        setPropertyCalls: setters => setters.SetProperty(
                                propertyExpression: account => account.EmailConfirmed,
                                valueExpression: true),
                        cancellationToken: Token);
        changed.ShouldBe(expected: 1);
        return accountId;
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

    private static async Task<LoginChangeResultDto> ChangeAsync(
            ResumeApiFactory factory,
            Func<IAccountLoginStore, Task<LoginChangeResultDto>> change)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        return await change(scope.ServiceProvider.GetRequiredService<IAccountLoginStore>());
    }

    private static async Task<LoginChangeResultDto> AddPasswordAsync(
            ResumeApiFactory factory,
            Guid accountId,
            string? securityStamp = null)
    {
        string stamp = securityStamp
                ?? await TestAccounts.SecurityStampOfAsync(factory: factory, accountId: accountId);
        return await ChangeAsync(
                factory: factory,
                change: store => store.AddPasswordAsync(
                        accountId: accountId,
                        password: NewPassword,
                        securityStamp: stamp,
                        cancellationToken: Token));
    }

    private static async Task<LoginChangeResultDto> RemovePasswordAsync(
            ResumeApiFactory factory,
            Guid accountId,
            string? securityStamp = null)
    {
        string stamp = securityStamp
                ?? await TestAccounts.SecurityStampOfAsync(factory: factory, accountId: accountId);
        return await ChangeAsync(
                factory: factory,
                change: store => store.RemovePasswordAsync(
                        accountId: accountId,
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
        return await ChangeAsync(
                factory: factory,
                change: store => store.RemoveLoginAsync(
                        accountId: accountId,
                        provider: Provider,
                        securityStamp: stamp,
                        cancellationToken: Token));
    }

    private static async Task<LoginChangeResultDto> ChangeAsync(
            ResumeApiFactory factory,
            Guid accountId,
            string change,
            string stamp)
    {
        return change switch
        {
            AddsThePassword => await AddPasswordAsync(factory: factory, accountId: accountId, securityStamp: stamp),
            RemovesThePassword => await RemovePasswordAsync(
                    factory: factory,
                    accountId: accountId,
                    securityStamp: stamp),
            _ => await RemoveLoginAsync(factory: factory, accountId: accountId, securityStamp: stamp),
        };
    }

    private static async Task RenewTheStampAsync(ResumeApiFactory factory, Guid accountId)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        UserManager<StoredAccount> accounts = scope.ServiceProvider.GetRequiredService<UserManager<StoredAccount>>();
        StoredAccount? account = await accounts.FindByIdAsync(userId: accountId.ToString());
        IdentityResult renewed = await accounts.UpdateSecurityStampAsync(user: account.ShouldNotBeNull());
        renewed.Succeeded.ShouldBeTrue();
    }

    private static async Task<PasswordCheckResultDto> CheckAsync(ResumeApiFactory factory, string password)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountSignInStore store = scope.ServiceProvider.GetRequiredService<IAccountSignInStore>();
        return await store.CheckPasswordAsync(email: Email, password: password, cancellationToken: Token);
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

    /// <summary>
    /// What a test does at the moment a change of an account is about to be stored, after the account was read
    /// and the change was judged. With nothing set, the change is stored at once.
    /// </summary>
    private sealed class StoreSeam
    {
        /// <summary>Gets or sets what runs before a change of an account is stored, or nothing.</summary>
        internal Func<Task>? BeforeStore
        {
            get { return Volatile.Read(location: ref _beforeStore); }
            set { Volatile.Write(location: ref _beforeStore, value: value); }
        }

        private Func<Task>? _beforeStore;
    }

    /// <summary>
    /// A gate for two calls: the first call waits until the second arrives, or until the time-out, and every
    /// later call passes at once.
    /// </summary>
    private sealed class PairGate
    {
        /// <summary>Passes the gate, after a wait for the other call.</summary>
        /// <returns>A task that completes when the call may go on.</returns>
        internal async Task PassAsync()
        {
            if (Interlocked.Increment(location: ref _arrived) >= Pair)
            {
                _ = _open.TrySetResult();
            }

            await _open.Task.WaitAsync(timeout: _gateTimeout, cancellationToken: Token);
        }

        private readonly TaskCompletionSource _open = new(
                creationOptions: TaskCreationOptions.RunContinuationsAsynchronously);

        private int _arrived;
    }

    /// <summary>
    /// A user validator beside the one of the product. It refuses nothing; it only runs what the seam of the
    /// test holds, just before a change of an account is stored.
    /// </summary>
    private sealed class HeldUserValidator : IUserValidator<StoredAccount>
    {
        /// <summary>Initializes a new instance of the <see cref="HeldUserValidator"/> class.</summary>
        /// <param name="seam">The seam of the test.</param>
        public HeldUserValidator(StoreSeam seam)
        {
            _seam = seam;
        }

        /// <inheritdoc />
        public async Task<IdentityResult> ValidateAsync(UserManager<StoredAccount> manager, StoredAccount user)
        {
            Func<Task>? beforeStore = _seam.BeforeStore;
            if (beforeStore is not null)
            {
                await beforeStore();
            }

            return IdentityResult.Success;
        }

        private readonly StoreSeam _seam;
    }
}
