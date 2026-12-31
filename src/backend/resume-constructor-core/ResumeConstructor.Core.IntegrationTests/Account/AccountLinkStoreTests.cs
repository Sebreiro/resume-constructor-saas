using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using StoredAccount = ResumeConstructor.Core.DAL.Accounts.Account;

namespace ResumeConstructor.Core.IntegrationTests.Account;

/// <summary>
/// Proofs at the link port of the data access layer, on the real host: a test opens a scope on the services of
/// its host, as a request does, makes a token through the account port, uses it through the link port and
/// checks passwords through the sign-in port. The hosts keep the system clock, because Identity counts the
/// lifetime of a token on the system clock: a test of a lifetime sets it to one second on a host of its own and
/// waits in real time, and a second host on the same database, with the usual lifetime, shows that the age of
/// the token was the only thing wrong with it.
/// </summary>
public sealed class AccountLinkStoreTests
{
    /// <summary>A fresh verification token of an account verifies its address.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ConfirmEmailAsync_FreshToken_VerifiesTheAddress()
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount before = await AddAccountAsync(factory: factory, email: Email, verified: false);
        string token = await TokenAsync(factory: factory, accountId: before.Id, reset: false);

        LinkOutcome outcome = await ConfirmAsync(factory: factory, accountId: before.Id, token: token);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: before.Id);

        before.EmailConfirmed.ShouldBeFalse();
        outcome.ShouldBe(expected: LinkOutcome.Done);
        after.EmailConfirmed.ShouldBeTrue();
    }

    /// <summary>
    /// The same verification token used a second time is done again, and the address stays verified: the page
    /// of the link may post twice.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ConfirmEmailAsync_SameTokenAgain_IsDoneAgain()
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount account = await AddAccountAsync(factory: factory, email: Email, verified: false);
        string token = await TokenAsync(factory: factory, accountId: account.Id, reset: false);

        LinkOutcome first = await ConfirmAsync(factory: factory, accountId: account.Id, token: token);
        LinkOutcome second = await ConfirmAsync(factory: factory, accountId: account.Id, token: token);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: account.Id);

        first.ShouldBe(expected: LinkOutcome.Done);
        second.ShouldBe(expected: LinkOutcome.Done);
        after.EmailConfirmed.ShouldBeTrue();
    }

    /// <summary>
    /// Every verification link that is wrong gives the one answer "link invalid" and verifies nothing: a text
    /// that is not URL-safe Base64, a token with a changed character, the token of another account, an id that
    /// has no account, and a reset token used as a verification token.
    /// </summary>
    /// <param name="badInput">What is wrong with the link.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(NotUrlSafe)]
    [InlineData(Changed)]
    [InlineData(OfAnotherAccount)]
    [InlineData(UnknownAccount)]
    [InlineData(OfTheOtherKind)]
    public async Task ConfirmEmailAsync_BadInput_IsLinkInvalid(string badInput)
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount before = await AddAccountAsync(factory: factory, email: Email, verified: false);
        (Guid accountId, string token) = await BadLinkAsync(
                factory: factory,
                badInput: badInput,
                accountId: before.Id,
                reset: false);

        LinkOutcome outcome = await ConfirmAsync(factory: factory, accountId: accountId, token: token);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: before.Id);

        outcome.ShouldBe(expected: LinkOutcome.LinkInvalid);
        after.EmailConfirmed.ShouldBeFalse();
        after.ConcurrencyStamp.ShouldBe(expected: before.ConcurrencyStamp);
    }

    /// <summary>
    /// A verification token older than its lifetime is "link invalid" and verifies nothing. The token is used on
    /// a host whose verification links live one second, after a wait in real time of more than that second. The
    /// same token is then done on a host on the same database whose links live a day, so only its age was wrong.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ConfirmEmailAsync_TokenOlderThanItsLifetime_IsLinkInvalid()
    {
        await using ResumeApiFactory usual = CreateFactory();
        StoredAccount account = await AddAccountAsync(factory: usual, email: Email, verified: false);
        await using WebApplicationFactory<Program> shortLived = OnTheSameDatabase(
                shared: usual,
                key: "Account:VerificationLinkLifetime",
                value: OneSecond);
        string token = await TokenAsync(factory: shortLived, accountId: account.Id, reset: false);

        await Task.Delay(delay: _longerThanTheShortLifetime, cancellationToken: Token);
        LinkOutcome tooOld = await ConfirmAsync(factory: shortLived, accountId: account.Id, token: token);
        StoredAccount afterTooOld = await ReadAccountAsync(factory: usual, accountId: account.Id);
        LinkOutcome withinADay = await ConfirmAsync(factory: usual, accountId: account.Id, token: token);

        tooOld.ShouldBe(expected: LinkOutcome.LinkInvalid);
        afterTooOld.EmailConfirmed.ShouldBeFalse();
        withinADay.ShouldBe(expected: LinkOutcome.Done);
    }

    /// <summary>
    /// The use of a verification link does not change the security stamp or the password of the account, neither
    /// when the link is wrong nor when it verifies the address: no session and no other link of the account ends.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ConfirmEmailAsync_AnyOutcome_DoesNotChangeTheSecurityStamp()
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount before = await AddAccountAsync(factory: factory, email: Email, verified: false);
        string token = await TokenAsync(factory: factory, accountId: before.Id, reset: false);

        LinkOutcome invalid = await ConfirmAsync(factory: factory, accountId: before.Id, token: Change(token: token));
        StoredAccount afterInvalid = await ReadAccountAsync(factory: factory, accountId: before.Id);
        LinkOutcome done = await ConfirmAsync(factory: factory, accountId: before.Id, token: token);
        StoredAccount afterDone = await ReadAccountAsync(factory: factory, accountId: before.Id);

        invalid.ShouldBe(expected: LinkOutcome.LinkInvalid);
        done.ShouldBe(expected: LinkOutcome.Done);
        before.SecurityStamp.ShouldNotBeNullOrWhiteSpace();
        afterInvalid.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        afterDone.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        afterDone.PasswordHash.ShouldBe(expected: before.PasswordHash);
        afterDone.EmailConfirmed.ShouldBeTrue();
    }

    /// <summary>
    /// Two uses of one verification token at the same moment are both done, and the address is verified. A
    /// stand-in beside the user validator of the product holds each call until both are about to store, so both
    /// have read the account before either changes it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ConfirmEmailAsync_SameTokenTwiceAtOnce_IsDoneForBoth()
    {
        var gate = new PairGate();
        await using ResumeApiFactory factory = CreateFactory(gate: gate);
        StoredAccount account = await AddAccountAsync(factory: factory, email: Email, verified: false);
        string token = await TokenAsync(factory: factory, accountId: account.Id, reset: false);
        gate.Arm();

        LinkOutcome[] outcomes = await Task.WhenAll(
                Task.Run(
                        function: () => ConfirmAsync(factory: factory, accountId: account.Id, token: token),
                        cancellationToken: Token),
                Task.Run(
                        function: () => ConfirmAsync(factory: factory, accountId: account.Id, token: token),
                        cancellationToken: Token));
        gate.Open();
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: account.Id);

        outcomes.ShouldBe(expected: [LinkOutcome.Done, LinkOutcome.Done]);
        after.EmailConfirmed.ShouldBeTrue();
    }

    /// <summary>
    /// A fresh reset token sets the new password and changes the security stamp: afterwards the sign-in port
    /// rejects the old password and accepts the new one, with the new stamp.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ResetPasswordAsync_FreshToken_SetsThePasswordAndChangesTheStamp()
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount before = await AddAccountAsync(factory: factory, email: Email);
        string token = await TokenAsync(factory: factory, accountId: before.Id, reset: true);

        LinkOutcome outcome = await ResetAsync(factory: factory, accountId: before.Id, token: token);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: before.Id);
        PasswordCheckResultDto old = await CheckAsync(factory: factory, password: TestAccounts.Password);
        PasswordCheckResultDto fresh = await CheckAsync(factory: factory, password: NewPassword);

        outcome.ShouldBe(expected: LinkOutcome.Done);
        after.SecurityStamp.ShouldNotBeNullOrWhiteSpace();
        after.SecurityStamp.ShouldNotBe(expected: before.SecurityStamp, comparer: StringComparer.Ordinal);
        after.PasswordHash.ShouldNotBe(expected: before.PasswordHash, comparer: StringComparer.Ordinal);
        old.Outcome.ShouldBe(expected: PasswordCheckOutcome.Rejected);
        fresh.Outcome.ShouldBe(expected: PasswordCheckOutcome.Accepted);
        fresh.SecurityStamp.ShouldBe(expected: after.SecurityStamp);
    }

    /// <summary>
    /// A reset token works once: the second use of the same token is "link invalid" and sets nothing, so the
    /// password of the first use stays and the password of the second use is rejected.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ResetPasswordAsync_SameTokenAgain_IsLinkInvalid()
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount account = await AddAccountAsync(factory: factory, email: Email);
        string token = await TokenAsync(factory: factory, accountId: account.Id, reset: true);

        LinkOutcome first = await ResetAsync(factory: factory, accountId: account.Id, token: token);
        StoredAccount afterFirst = await ReadAccountAsync(factory: factory, accountId: account.Id);
        LinkOutcome second = await ResetAsync(
                factory: factory,
                accountId: account.Id,
                token: token,
                newPassword: SecondNewPassword);
        StoredAccount afterSecond = await ReadAccountAsync(factory: factory, accountId: account.Id);
        PasswordCheckResultDto ofTheFirst = await CheckAsync(factory: factory, password: NewPassword);
        PasswordCheckResultDto ofTheSecond = await CheckAsync(factory: factory, password: SecondNewPassword);

        first.ShouldBe(expected: LinkOutcome.Done);
        second.ShouldBe(expected: LinkOutcome.LinkInvalid);
        afterSecond.PasswordHash.ShouldBe(expected: afterFirst.PasswordHash);
        afterSecond.SecurityStamp.ShouldBe(expected: afterFirst.SecurityStamp);
        ofTheFirst.Outcome.ShouldBe(expected: PasswordCheckOutcome.Accepted);
        ofTheSecond.Outcome.ShouldBe(expected: PasswordCheckOutcome.Rejected);
    }

    /// <summary>
    /// A reset marks the address of an account verified, because the link reached that mailbox: an account that
    /// was not verified is verified afterwards, and the sign-in port accepts the new password.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ResetPasswordAsync_UnverifiedAccount_MarksTheAddressVerified()
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount before = await AddAccountAsync(factory: factory, email: Email, verified: false);
        string token = await TokenAsync(factory: factory, accountId: before.Id, reset: true);

        LinkOutcome outcome = await ResetAsync(factory: factory, accountId: before.Id, token: token);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: before.Id);
        PasswordCheckResultDto fresh = await CheckAsync(factory: factory, password: NewPassword);

        before.EmailConfirmed.ShouldBeFalse();
        outcome.ShouldBe(expected: LinkOutcome.Done);
        after.EmailConfirmed.ShouldBeTrue();
        fresh.Outcome.ShouldBe(expected: PasswordCheckOutcome.Accepted);
    }

    /// <summary>
    /// A reset clears the lock of an account: an account that five wrong passwords locked, which has a stored
    /// end of the lock and whose right password the sign-in port rejects, is not locked after the reset: its
    /// stored end of the lock is gone, and the sign-in port accepts the new password at once.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ResetPasswordAsync_LockedAccount_ClearsTheLockout()
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount account = await AddAccountAsync(factory: factory, email: Email);
        await CheckWrongAsync(factory: factory, times: FailuresThatLock);
        PasswordCheckResultDto locked = await CheckAsync(factory: factory, password: TestAccounts.Password);
        StoredAccount before = await ReadAccountAsync(factory: factory, accountId: account.Id);
        string token = await TokenAsync(factory: factory, accountId: account.Id, reset: true);

        LinkOutcome outcome = await ResetAsync(factory: factory, accountId: account.Id, token: token);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: account.Id);
        PasswordCheckResultDto fresh = await CheckAsync(factory: factory, password: NewPassword);

        locked.Outcome.ShouldBe(expected: PasswordCheckOutcome.Rejected);
        before.LockoutEnd.ShouldNotBeNull();
        outcome.ShouldBe(expected: LinkOutcome.Done);
        after.LockoutEnd.ShouldBeNull();
        after.AccessFailedCount.ShouldBe(expected: 0);
        fresh.Outcome.ShouldBe(expected: PasswordCheckOutcome.Accepted);
    }

    /// <summary>
    /// A reset clears the count of wrong passwords of an account that is not locked yet: after four wrong
    /// passwords and a reset the stored count is zero.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ResetPasswordAsync_AccountWithWrongPasswords_ClearsTheCount()
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount account = await AddAccountAsync(factory: factory, email: Email);
        await CheckWrongAsync(factory: factory, times: FailuresThatLock - 1);
        StoredAccount counted = await ReadAccountAsync(factory: factory, accountId: account.Id);
        string token = await TokenAsync(factory: factory, accountId: account.Id, reset: true);

        LinkOutcome outcome = await ResetAsync(factory: factory, accountId: account.Id, token: token);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: account.Id);

        counted.AccessFailedCount.ShouldBe(expected: FailuresThatLock - 1);
        outcome.ShouldBe(expected: LinkOutcome.Done);
        after.AccessFailedCount.ShouldBe(expected: 0);
    }

    /// <summary>
    /// Every reset link that is wrong gives the one answer "link invalid" and keeps the password: a text that is
    /// not URL-safe Base64, a token with a changed character, the token of another account, an id that has no
    /// account, and a verification token used as a reset token. The stored account is as it was, and the sign-in
    /// port still accepts the old password.
    /// </summary>
    /// <param name="badInput">What is wrong with the link.</param>
    /// <returns>A task that completes when the test has run.</returns>
    [Theory]
    [InlineData(NotUrlSafe)]
    [InlineData(Changed)]
    [InlineData(OfAnotherAccount)]
    [InlineData(UnknownAccount)]
    [InlineData(OfTheOtherKind)]
    public async Task ResetPasswordAsync_BadInput_IsLinkInvalidAndKeepsThePassword(string badInput)
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount before = await AddAccountAsync(factory: factory, email: Email);
        (Guid accountId, string token) = await BadLinkAsync(
                factory: factory,
                badInput: badInput,
                accountId: before.Id,
                reset: true);

        LinkOutcome outcome = await ResetAsync(factory: factory, accountId: accountId, token: token);
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: before.Id);
        PasswordCheckResultDto old = await CheckAsync(factory: factory, password: TestAccounts.Password);

        outcome.ShouldBe(expected: LinkOutcome.LinkInvalid);
        after.PasswordHash.ShouldBe(expected: before.PasswordHash);
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        after.ConcurrencyStamp.ShouldBe(expected: before.ConcurrencyStamp);
        old.Outcome.ShouldBe(expected: PasswordCheckOutcome.Accepted);
    }

    /// <summary>
    /// A reset token older than its lifetime is "link invalid" and keeps the password. The token is used on a
    /// host whose reset links live one second, after a wait in real time of more than that second. The same
    /// token is then done on a host on the same database whose links live an hour, so only its age was wrong.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ResetPasswordAsync_TokenOlderThanItsLifetime_IsLinkInvalid()
    {
        await using ResumeApiFactory usual = CreateFactory();
        StoredAccount before = await AddAccountAsync(factory: usual, email: Email);
        await using WebApplicationFactory<Program> shortLived = OnTheSameDatabase(
                shared: usual,
                key: "Account:ResetLinkLifetime",
                value: OneSecond);
        string token = await TokenAsync(factory: shortLived, accountId: before.Id, reset: true);

        await Task.Delay(delay: _longerThanTheShortLifetime, cancellationToken: Token);
        LinkOutcome tooOld = await ResetAsync(factory: shortLived, accountId: before.Id, token: token);
        StoredAccount afterTooOld = await ReadAccountAsync(factory: usual, accountId: before.Id);
        LinkOutcome withinAnHour = await ResetAsync(factory: usual, accountId: before.Id, token: token);

        tooOld.ShouldBe(expected: LinkOutcome.LinkInvalid);
        afterTooOld.PasswordHash.ShouldBe(expected: before.PasswordHash);
        afterTooOld.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        withinAnHour.ShouldBe(expected: LinkOutcome.Done);
    }

    /// <summary>
    /// Two uses of one reset token at the same moment, each with a password of its own, set one password: one
    /// use is done and the other is "link invalid", and the sign-in port accepts exactly one of the two
    /// passwords. A stand-in beside the user validator of the product holds each call until both are about to
    /// store, so both have read the account and found the token right before either changes the account.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ResetPasswordAsync_SameTokenTwiceAtOnce_SetsOnePassword()
    {
        var gate = new PairGate();
        await using ResumeApiFactory factory = CreateFactory(gate: gate);
        StoredAccount account = await AddAccountAsync(factory: factory, email: Email);
        string token = await TokenAsync(factory: factory, accountId: account.Id, reset: true);
        gate.Arm();

        LinkOutcome[] outcomes = await Task.WhenAll(
                Task.Run(
                        function: () => ResetAsync(factory: factory, accountId: account.Id, token: token),
                        cancellationToken: Token),
                Task.Run(
                        function: () => ResetAsync(
                                factory: factory,
                                accountId: account.Id,
                                token: token,
                                newPassword: SecondNewPassword),
                        cancellationToken: Token));
        gate.Open();
        PasswordCheckResultDto ofTheFirst = await CheckAsync(factory: factory, password: NewPassword);
        PasswordCheckResultDto ofTheSecond = await CheckAsync(factory: factory, password: SecondNewPassword);

        outcomes.ShouldBe(expected: [LinkOutcome.Done, LinkOutcome.LinkInvalid], ignoreOrder: true);
        PasswordCheckOutcome[] checks = [ofTheFirst.Outcome, ofTheSecond.Outcome];
        checks.ShouldBe(
                expected: [PasswordCheckOutcome.Accepted, PasswordCheckOutcome.Rejected],
                ignoreOrder: true);
        (outcomes[0] == LinkOutcome.Done).ShouldBe(expected: ofTheFirst.Outcome == PasswordCheckOutcome.Accepted);
    }

    /// <summary>
    /// A new password that Identity refuses makes the call throw, with the error codes of Identity in the
    /// message and nothing of the account, and sets nothing. The token is not spent by the failure: the next
    /// use with a password is done.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task ResetPasswordAsync_PasswordIdentityRefuses_ThrowsAndKeepsThePassword()
    {
        await using ResumeApiFactory factory = CreateFactory();
        StoredAccount before = await AddAccountAsync(factory: factory, email: Email);
        string token = await TokenAsync(factory: factory, accountId: before.Id, reset: true);

        InvalidOperationException exception = await Should.ThrowAsync<InvalidOperationException>(
                actual: () => ResetAsync(
                        factory: factory,
                        accountId: before.Id,
                        token: token,
                        newPassword: string.Empty));
        StoredAccount after = await ReadAccountAsync(factory: factory, accountId: before.Id);
        LinkOutcome next = await ResetAsync(factory: factory, accountId: before.Id, token: token);

        exception.Message.ShouldBe(
                expected: "Identity did not set the password of the account: "
                        + "PasswordTooShort, PasswordRequiresUniqueChars.");
        after.PasswordHash.ShouldBe(expected: before.PasswordHash);
        after.SecurityStamp.ShouldBe(expected: before.SecurityStamp);
        next.ShouldBe(expected: LinkOutcome.Done);
    }

    private const string Email = "Ada.Lovelace@Example.test";
    private const string OtherEmail = "Alan.Turing@Example.test";
    private const string WrongPassword = "Wrong-Password-No-002";
    private const string NewPassword = "New-Password-No-003";
    private const string SecondNewPassword = "New-Password-No-004";
    private const string DatabasePathKey = "Database:Path";
    private const string OneSecond = "00:00:01";
    private const int FailuresThatLock = 5;
    private const int Pair = 2;

    private const string NotUrlSafe = "a text that is not URL-safe Base64";
    private const string Changed = "a token with a changed character";
    private const string OfAnotherAccount = "the token of another account";
    private const string UnknownAccount = "an id that has no account";
    private const string OfTheOtherKind = "a token of the other kind of link";

    private static readonly TimeSpan _longerThanTheShortLifetime = TimeSpan.FromMilliseconds(milliseconds: 1500);

    private static readonly TimeSpan _gateTimeout = TimeSpan.FromSeconds(seconds: 10);

    private static CancellationToken Token
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static ResumeApiFactory CreateFactory(PairGate? gate = null)
    {
        if (gate is null)
        {
            return new ResumeApiFactory();
        }

        return new ResumeApiFactory(testServices: services =>
        {
            services.AddSingleton(implementationInstance: gate);
            services.AddScoped<IUserValidator<StoredAccount>, GatedUserValidator>();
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

    private static string Change(string token)
    {
        int middle = token.Length / 2;
        char other = token[middle] == 'A' ? 'B' : 'A';
        return $"{token[..middle]}{other}{token[(middle + 1)..]}";
    }

    private static bool HasAddress(StoredAccount account, string email)
    {
        return string.Equals(a: account.Email, b: email, comparisonType: StringComparison.Ordinal);
    }

    private static async Task<(Guid AccountId, string Token)> BadLinkAsync(
            ResumeApiFactory factory,
            string badInput,
            Guid accountId,
            bool reset)
    {
        StoredAccount other = await AddAccountAsync(factory: factory, email: OtherEmail);
        string right = await TokenAsync(factory: factory, accountId: accountId, reset: reset);
        string ofTheOther = await TokenAsync(factory: factory, accountId: other.Id, reset: reset);
        string otherKind = await TokenAsync(factory: factory, accountId: accountId, reset: !reset);
        return badInput switch
        {
            NotUrlSafe => (AccountId: accountId, Token: "a+b/c="),
            Changed => (AccountId: accountId, Token: Change(token: right)),
            OfAnotherAccount => (AccountId: accountId, Token: ofTheOther),
            UnknownAccount => (AccountId: Guid.NewGuid(), Token: right),
            OfTheOtherKind => (AccountId: accountId, Token: otherKind),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(badInput)),
        };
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

    private static async Task<string> TokenAsync(WebApplicationFactory<Program> factory, Guid accountId, bool reset)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountStore store = scope.ServiceProvider.GetRequiredService<IAccountStore>();
        string? token = reset
                ? await store.CreatePasswordResetTokenAsync(accountId: accountId, cancellationToken: Token)
                : await store.CreateEmailVerificationTokenAsync(accountId: accountId, cancellationToken: Token);
        return token.ShouldNotBeNull();
    }

    private static async Task<LinkOutcome> ConfirmAsync(
            WebApplicationFactory<Program> factory,
            Guid accountId,
            string token)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountLinkStore store = scope.ServiceProvider.GetRequiredService<IAccountLinkStore>();
        return await store.ConfirmEmailAsync(accountId: accountId, token: token, cancellationToken: Token);
    }

    private static async Task<LinkOutcome> ResetAsync(
            WebApplicationFactory<Program> factory,
            Guid accountId,
            string token,
            string newPassword = NewPassword)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountLinkStore store = scope.ServiceProvider.GetRequiredService<IAccountLinkStore>();
        return await store.ResetPasswordAsync(
                accountId: accountId,
                token: token,
                newPassword: newPassword,
                cancellationToken: Token);
    }

    private static async Task<PasswordCheckResultDto> CheckAsync(
            WebApplicationFactory<Program> factory,
            string password)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IAccountSignInStore store = scope.ServiceProvider.GetRequiredService<IAccountSignInStore>();
        return await store.CheckPasswordAsync(email: Email, password: password, cancellationToken: Token);
    }

    private static async Task CheckWrongAsync(WebApplicationFactory<Program> factory, int times)
    {
        for (int index = 0; index < times; index++)
        {
            PasswordCheckResultDto result = await CheckAsync(factory: factory, password: WrongPassword);
            result.Outcome.ShouldBe(expected: PasswordCheckOutcome.Rejected);
        }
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
    /// A gate for two calls. Until a test arms it, every call passes. Once armed, the first call waits until
    /// the second arrives, or until the time-out; every later call passes at once.
    /// </summary>
    private sealed class PairGate
    {
        /// <summary>Arms the gate: from now on the first call waits for the second.</summary>
        internal void Arm()
        {
            Volatile.Write(location: ref _armed, value: true);
        }

        /// <summary>Opens the gate for good: a call that waits goes on, and every later call passes.</summary>
        internal void Open()
        {
            _ = _open.TrySetResult();
        }

        /// <summary>Passes the gate, after a wait for the other call when the gate is armed.</summary>
        /// <returns>A task that completes when the call may go on.</returns>
        internal async Task PassAsync()
        {
            if (!Volatile.Read(location: ref _armed))
            {
                return;
            }

            if (Interlocked.Increment(location: ref _arrived) >= Pair)
            {
                _ = _open.TrySetResult();
            }

            await _open.Task.WaitAsync(timeout: _gateTimeout, cancellationToken: Token);
        }

        private readonly TaskCompletionSource _open = new(
                creationOptions: TaskCreationOptions.RunContinuationsAsynchronously);

        private bool _armed;
        private int _arrived;
    }

    /// <summary>
    /// A user validator beside the one of the product. It refuses nothing; it only holds a change of an account
    /// at the gate of the test, just before the change is stored.
    /// </summary>
    private sealed class GatedUserValidator : IUserValidator<StoredAccount>
    {
        /// <summary>Initializes a new instance of the <see cref="GatedUserValidator"/> class.</summary>
        /// <param name="gate">The gate of the test.</param>
        public GatedUserValidator(PairGate gate)
        {
            _gate = gate;
        }

        /// <inheritdoc />
        public async Task<IdentityResult> ValidateAsync(UserManager<StoredAccount> manager, StoredAccount user)
        {
            await _gate.PassAsync();
            return IdentityResult.Success;
        }

        private readonly PairGate _gate;
    }
}
