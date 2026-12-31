using System;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Persistence;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// The sign-in port on Identity's user manager, its password hasher and the EF Core context of the request. The
/// lockout is Identity's: its members count the wrong passwords, lock the account and tell whether it is locked,
/// and they count the time of a lock on the system clock. The class writes no log entry, so no address and no
/// password can reach a log through it.
/// </summary>
internal sealed class AccountSignInStore : IAccountSignInStore
{
    /// <summary>Initializes a new instance of the <see cref="AccountSignInStore"/> class.</summary>
    /// <param name="context">The EF Core context of the request, shared with the user manager's store.</param>
    /// <param name="userManager">Identity's user manager for an account.</param>
    /// <param name="timeProvider">The clock that gives the current time.</param>
    public AccountSignInStore(ResumeDbContext context, UserManager<Account> userManager, TimeProvider timeProvider)
    {
        _context = context;
        _userManager = userManager;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    /// <remarks>
    /// The order is fixed. An address without an account costs one check of the given password against a hash
    /// that belongs to nobody. An account that is locked is answered without a check of its password. Otherwise
    /// the password is checked once: a wrong one counts against the account, a right one clears the count. An
    /// account without a password is answered like a wrong password, after a check against the hash of nobody.
    /// The id, the security stamp and the verified flag of an answer are the ones that were read together with
    /// the hash the password was checked against.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Identity refused to store the count, the lock or the hash for a reason other than a change of the account
    /// by another request. The message holds the error codes of Identity and nothing of the account.
    /// </exception>
    public async Task<PasswordCheckResultDto> CheckPasswordAsync(
            string email,
            string password,
            CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Account? account = await _userManager.FindByEmailAsync(email: email.Trim());
        if (account is null)
        {
            _ = Verify(account: _nobody, storedHash: null, password: password);
            return Answer(outcome: PasswordCheckOutcome.Rejected);
        }

        if (await _userManager.IsLockedOutAsync(user: account))
        {
            return await LockedOutAsync(account: account);
        }

        PasswordVerificationResult verification = Verify(
                account: account,
                storedHash: account.PasswordHash,
                password: password);
        if (verification == PasswordVerificationResult.Failed)
        {
            await StoreAsync(
                    account: account,
                    change: _userManager.AccessFailedAsync,
                    action: "count the wrong password of the account",
                    cancellationToken: cancellationToken);
            return Answer(outcome: PasswordCheckOutcome.Rejected);
        }

        return await AcceptAsync(
                account: account,
                password: password,
                rehash: verification == PasswordVerificationResult.SuccessRehashNeeded,
                cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<string?> GetSecurityStampAsync(Guid accountId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Account? account = await _userManager.FindByIdAsync(userId: accountId.ToString());
        if (account is null)
        {
            return null;
        }

        return await _userManager.GetSecurityStampAsync(user: account);
    }

    /// <summary>
    /// How often a change of an account is tried when another request changed the same account in between. Each
    /// try that fails was beaten by one stored change of another request, so five wrong passwords that arrive
    /// together are all counted.
    /// </summary>
    private const int StoreAttempts = 5;

    private const int NobodysPasswordLength = 64;

    /// <summary>
    /// The account of nobody: what the hasher is given when a password is checked for an address that has no
    /// account, or for an account that has no password.
    /// </summary>
    private static readonly Account _nobody = new(
            id: Guid.Empty,
            email: string.Empty,
            language: string.Empty,
            createdAt: DateTimeOffset.MinValue);

    /// <summary>
    /// The hash of nobody, made once per process from a random value with the hasher of the host, so it has the
    /// iteration count of the settings and a check against it costs what a check of a real account costs.
    /// </summary>
    private static string? _nobodysHash;

    private readonly ResumeDbContext _context;
    private readonly UserManager<Account> _userManager;
    private readonly TimeProvider _timeProvider;

    private static PasswordCheckResultDto Answer(PasswordCheckOutcome outcome)
    {
        return new PasswordCheckResultDto(outcome: outcome, accountId: null, securityStamp: null, lockedFor: null);
    }

    private static bool IsConcurrencyFailure(IdentityError error)
    {
        return error.Code is nameof(IdentityErrorDescriber.ConcurrencyFailure);
    }

    private static InvalidOperationException Refused(string action, IdentityResult result)
    {
        string codes = string.Join(separator: ", ", values: result.Errors.Select(selector: error => error.Code));
        return new InvalidOperationException(message: $"Identity did not {action}: {codes}.");
    }

    private PasswordVerificationResult Verify(Account account, string? storedHash, string password)
    {
        PasswordVerificationResult result = _userManager.PasswordHasher.VerifyHashedPassword(
                user: account,
                hashedPassword: storedHash ?? NobodysHash(),
                providedPassword: password);
        return storedHash is null ? PasswordVerificationResult.Failed : result;
    }

    private string NobodysHash()
    {
        return LazyInitializer.EnsureInitialized(
                target: ref _nobodysHash,
                valueFactory: () => _userManager.PasswordHasher.HashPassword(
                        user: _nobody,
                        password: RandomNumberGenerator.GetHexString(stringLength: NobodysPasswordLength)));
    }

    private async Task<PasswordCheckResultDto> LockedOutAsync(Account account)
    {
        DateTimeOffset? lockoutEnd = await _userManager.GetLockoutEndDateAsync(user: account);
        TimeSpan left = (lockoutEnd ?? DateTimeOffset.MinValue) - _timeProvider.GetUtcNow();
        return new PasswordCheckResultDto(
                outcome: PasswordCheckOutcome.LockedOut,
                accountId: null,
                securityStamp: null,
                lockedFor: left > TimeSpan.Zero ? left : TimeSpan.Zero);
    }

    private async Task<PasswordCheckResultDto> AcceptAsync(
            Account account,
            string password,
            bool rehash,
            CancellationToken cancellationToken)
    {
        Guid accountId = account.Id;
        bool verified = account.EmailConfirmed;
        string securityStamp = await _userManager.GetSecurityStampAsync(user: account);
        if (rehash)
        {
            await ReplaceHashAsync(account: account, password: password, cancellationToken: cancellationToken);
        }

        await StoreAsync(
                account: account,
                change: _userManager.ResetAccessFailedCountAsync,
                action: "clear the count of wrong passwords of the account",
                cancellationToken: cancellationToken);
        if (!verified)
        {
            return Answer(outcome: PasswordCheckOutcome.NotVerified);
        }

        return new PasswordCheckResultDto(
                outcome: PasswordCheckOutcome.Accepted,
                accountId: accountId,
                securityStamp: securityStamp,
                lockedFor: null);
    }

    /// <summary>
    /// Stores a hash of the accepted password with the iteration count of the settings. Only the hash changes:
    /// the security stamp stays, so no session ends. The change is tried once; when another request changed the
    /// account in between, the hash stays as it is and the next accepted check replaces it.
    /// </summary>
    private async Task ReplaceHashAsync(Account account, string password, CancellationToken cancellationToken)
    {
        account.PasswordHash = _userManager.PasswordHasher.HashPassword(user: account, password: password);
        IdentityResult result = await _userManager.UpdateAsync(user: account);
        if (!result.Succeeded)
        {
            await ReloadAsync(
                    account: account,
                    result: result,
                    action: "store the stronger hash of the account",
                    cancellationToken: cancellationToken);
        }
    }

    /// <summary>
    /// Makes a change of an account through the user manager. When another request changed the account in
    /// between, the account is read again and the change is made again, at most <see cref="StoreAttempts"/>
    /// times; after that the change is given up without an error.
    /// </summary>
    private async Task StoreAsync(
            Account account,
            Func<Account, Task<IdentityResult>> change,
            string action,
            CancellationToken cancellationToken)
    {
        for (int attempt = 0; attempt < StoreAttempts; attempt++)
        {
            IdentityResult result = await change(account);
            if (result.Succeeded)
            {
                return;
            }

            await ReloadAsync(account: account, result: result, action: action, cancellationToken: cancellationToken);
        }
    }

    /// <summary>
    /// Reads an account again after a change that another request beat, so the context holds what is stored and
    /// nothing of the failed change. Any other refusal of Identity is an error.
    /// </summary>
    private async Task ReloadAsync(
            Account account,
            IdentityResult result,
            string action,
            CancellationToken cancellationToken)
    {
        if (!result.Errors.All(predicate: IsConcurrencyFailure))
        {
            _context.ChangeTracker.Clear();
            throw Refused(action: action, result: result);
        }

        await _context.Entry(entity: account).ReloadAsync(cancellationToken: cancellationToken);
    }
}
