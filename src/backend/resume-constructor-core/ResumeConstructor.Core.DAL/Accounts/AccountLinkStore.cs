using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using ResumeConstructor.Core.DAL.Abstractions.Account;
using ResumeConstructor.Core.DAL.Persistence;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// The link port on Identity's user manager and the EF Core context of the request. A token comes in the form
/// <see cref="LinkToken"/> gives it and is judged by the token provider of Identity that made it: the default
/// provider for a verification link, the provider of the reset link for a reset. Identity counts the lifetime
/// of a token on the system clock. Neither member signs anybody in, and the class writes no log entry, so no
/// token and no password can reach a log through it.
/// </summary>
internal sealed class AccountLinkStore : IAccountLinkStore
{
    /// <summary>Initializes a new instance of the <see cref="AccountLinkStore"/> class.</summary>
    /// <param name="context">The EF Core context of the request, shared with the user manager's store.</param>
    /// <param name="userManager">Identity's user manager for an account.</param>
    public AccountLinkStore(ResumeDbContext context, UserManager<Account> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    /// <inheritdoc />
    /// <remarks>
    /// The user manager judges the token and stores the verified flag. When another request changed the account
    /// in between, the account is read again and the token is judged again.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Identity did not store the change for a reason other than a wrong token. The message holds the error
    /// codes of Identity and nothing of the account or the token.
    /// </exception>
    public async Task<LinkOutcome> ConfirmEmailAsync(Guid accountId, string token, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Account? account = await FindAsync(accountId: accountId);
        if (account is null || !LinkToken.TryDecode(text: token, token: out string identityToken))
        {
            return LinkOutcome.LinkInvalid;
        }

        IdentityResult result = await StoreAsync(
                account: account,
                change: stored => _userManager.ConfirmEmailAsync(user: stored, token: identityToken),
                cancellationToken: cancellationToken);
        return ToOutcome(result: result, action: "verify the address of the account");
    }

    /// <inheritdoc />
    /// <remarks>
    /// The order is fixed. The token is judged first, so a wrong link costs no hash. Then the new password is
    /// hashed, with no write to the database open. Then one write stores the hash, a new security stamp, the
    /// verified flag, no end of a lock and a count of zero, so all of it is stored or nothing. When another
    /// request changed the account in between, the account is read again and the token is judged again before
    /// the write is made again: of two uses of one token at the same moment, the second finds the stamp changed
    /// and is answered <see cref="LinkOutcome.LinkInvalid"/>.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// Identity refused the new password, or did not store the change for a reason other than a wrong token. The
    /// message holds the error codes of Identity and nothing of the account, the token or the password.
    /// </exception>
    public async Task<LinkOutcome> ResetPasswordAsync(
            Guid accountId,
            string token,
            string newPassword,
            CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Account? account = await FindAsync(accountId: accountId);
        if (account is null
                || !LinkToken.TryDecode(text: token, token: out string identityToken)
                || !await IsResetTokenAsync(account: account, identityToken: identityToken))
        {
            return LinkOutcome.LinkInvalid;
        }

        await ValidatePasswordAsync(account: account, password: newPassword);
        string hash = _userManager.PasswordHasher.HashPassword(user: account, password: newPassword);
        IdentityResult result = await StoreAsync(
                account: account,
                change: stored => SetPasswordAsync(account: stored, identityToken: identityToken, hash: hash),
                cancellationToken: cancellationToken);
        return ToOutcome(result: result, action: SetPasswordAction);
    }

    /// <summary>
    /// How often a change of an account is tried when another request changed the same account in between.
    /// </summary>
    private const int StoreAttempts = 5;

    private const string SetPasswordAction = "set the password of the account";

    private readonly ResumeDbContext _context;
    private readonly UserManager<Account> _userManager;

    private static bool IsInvalidToken(IdentityError error)
    {
        return error.Code is nameof(IdentityErrorDescriber.InvalidToken);
    }

    private static bool IsConcurrencyFailure(IdentityError error)
    {
        return error.Code is nameof(IdentityErrorDescriber.ConcurrencyFailure);
    }

    private static bool WasBeaten(IdentityResult result)
    {
        return !result.Succeeded && result.Errors.All(predicate: IsConcurrencyFailure);
    }

    private static InvalidOperationException Refused(string action, IdentityResult result)
    {
        string codes = string.Join(separator: ", ", values: result.Errors.Select(selector: error => error.Code));
        return new InvalidOperationException(message: $"Identity did not {action}: {codes}.");
    }

    private LinkOutcome ToOutcome(IdentityResult result, string action)
    {
        if (result.Succeeded)
        {
            return LinkOutcome.Done;
        }

        if (result.Errors.Any(predicate: IsInvalidToken))
        {
            return LinkOutcome.LinkInvalid;
        }

        _context.ChangeTracker.Clear();
        throw Refused(action: action, result: result);
    }

    private async Task<Account?> FindAsync(Guid accountId)
    {
        return await _userManager.FindByIdAsync(userId: accountId.ToString());
    }

    private async Task<bool> IsResetTokenAsync(Account account, string identityToken)
    {
        return await _userManager.VerifyUserTokenAsync(
                user: account,
                tokenProvider: _userManager.Options.Tokens.PasswordResetTokenProvider,
                purpose: UserManager<Account>.ResetPasswordTokenPurpose,
                token: identityToken);
    }

    private async Task ValidatePasswordAsync(Account account, string password)
    {
        foreach (IPasswordValidator<Account> validator in _userManager.PasswordValidators)
        {
            IdentityResult result = await validator.ValidateAsync(
                    manager: _userManager,
                    user: account,
                    password: password);
            if (!result.Succeeded)
            {
                throw Refused(action: SetPasswordAction, result: result);
            }
        }
    }

    /// <summary>
    /// Judges the reset token against the account as it is now, and then stores everything a reset changes in
    /// one write of the user manager, which also gives the account a new security stamp.
    /// </summary>
    private async Task<IdentityResult> SetPasswordAsync(Account account, string identityToken, string hash)
    {
        if (!await IsResetTokenAsync(account: account, identityToken: identityToken))
        {
            return IdentityResult.Failed(errors: _userManager.ErrorDescriber.InvalidToken());
        }

        account.PasswordHash = hash;
        account.EmailConfirmed = true;
        account.LockoutEnd = null;
        account.AccessFailedCount = 0;
        return await _userManager.UpdateSecurityStampAsync(user: account);
    }

    /// <summary>
    /// Makes a change of an account through the user manager. When another request changed the account in
    /// between, the account is read again and the change is made again, at most <see cref="StoreAttempts"/>
    /// times. The answer is the result of the last try.
    /// </summary>
    private async Task<IdentityResult> StoreAsync(
            Account account,
            Func<Account, Task<IdentityResult>> change,
            CancellationToken cancellationToken)
    {
        IdentityResult result = await change(account);
        for (int attempt = 1; attempt < StoreAttempts && WasBeaten(result: result); attempt++)
        {
            await _context.Entry(entity: account).ReloadAsync(cancellationToken: cancellationToken);
            result = await change(account);
        }

        return result;
    }
}
