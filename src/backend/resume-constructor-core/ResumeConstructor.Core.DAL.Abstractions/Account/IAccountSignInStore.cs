using System;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// Checks the password of an account and counts the wrong ones, and tells the security stamp of an account. It
/// signs nobody in: what follows an accepted password is for the caller to do.
/// </summary>
public interface IAccountSignInStore
{
    /// <summary>
    /// Checks an address and a password, and answers exactly one outcome. The blanks around the address are
    /// ignored, and its letter case does not matter. An address that has no account and a wrong password give
    /// the same answer, <see cref="PasswordCheckOutcome.Rejected"/>, and an address without an account costs the
    /// work of one password check too. An account that is locked gives that answer as well, whatever the
    /// password is, at the cost of one password check and with nothing stored, so no answer tells a locked
    /// account from an address that has no account. A wrong password for an account that is not locked counts
    /// against the account: the configured number of wrong passwords in a row locks it for the configured time.
    /// The right password clears that count; it is then answered with
    /// <see cref="PasswordCheckOutcome.NotVerified"/> when the address of the account is not verified, and with
    /// <see cref="PasswordCheckOutcome.Accepted"/>, the id and the security stamp of the account otherwise.
    /// The time an account stays locked is counted on the system clock, not on the clock of the host.
    /// </summary>
    /// <param name="email">The e-mail address the caller gave.</param>
    /// <param name="password">The password the caller gave.</param>
    /// <param name="cancellationToken">A token that cancels the call before the password is checked.</param>
    /// <returns>A task whose result is the outcome with what belongs to it.</returns>
    Task<PasswordCheckResultDto> CheckPasswordAsync(
            string email,
            string password,
            CancellationToken cancellationToken);

    /// <summary>
    /// Tells the security stamp of an account as it is stored now. A caller compares it with the stamp a session
    /// was made with: when the two differ, the password was set again after the session began.
    /// </summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result is the stamp, or nothing when no account has the id.</returns>
    Task<string?> GetSecurityStampAsync(Guid accountId, CancellationToken cancellationToken);
}
