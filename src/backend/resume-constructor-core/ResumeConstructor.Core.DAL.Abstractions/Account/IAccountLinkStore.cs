using System;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// Uses the token of a link that was sent to an account: the link that verifies the address, and the link that
/// sets a new password. The tokens are the ones <see cref="IAccountStore"/> makes. Neither member signs anybody
/// in. Every way a link can be wrong gives the one answer <see cref="LinkOutcome.LinkInvalid"/>. The lifetime of
/// a token is counted on the system clock, not on the clock of the host.
/// </summary>
public interface IAccountLinkStore
{
    /// <summary>
    /// Verifies the address of an account with the token of its verification link. The token can be used again
    /// within its lifetime, and the answer is <see cref="LinkOutcome.Done"/> again: an address that is verified
    /// stays verified. The use of the token changes nothing else of the account; its sessions and its other
    /// links stay valid.
    /// </summary>
    /// <param name="accountId">The id of the account the link names.</param>
    /// <param name="token">The token of the link, as it came with a request.</param>
    /// <param name="cancellationToken">A token that cancels the call before the address is verified.</param>
    /// <returns>
    /// A task whose result is <see cref="LinkOutcome.Done"/> when the address is verified, and
    /// <see cref="LinkOutcome.LinkInvalid"/> for every link that cannot be used.
    /// </returns>
    Task<LinkOutcome> ConfirmEmailAsync(Guid accountId, string token, CancellationToken cancellationToken);

    /// <summary>
    /// Sets a new password of an account with the token of its reset link. The token works once: with the new
    /// password the security stamp of the account changes, so the same token, every older link of the account
    /// and every session of the account end. The link reached the mailbox of the address, so the address is
    /// marked verified, and a lock of the account and its count of wrong passwords are cleared. All of it is
    /// stored together, or nothing. The rules of a password are checked by the caller before the call.
    /// </summary>
    /// <param name="accountId">The id of the account the link names.</param>
    /// <param name="token">The token of the link, as it came with a request.</param>
    /// <param name="newPassword">The new password of the account.</param>
    /// <param name="cancellationToken">A token that cancels the call before the password is set.</param>
    /// <returns>
    /// A task whose result is <see cref="LinkOutcome.Done"/> when the password is set, and
    /// <see cref="LinkOutcome.LinkInvalid"/> for every link that cannot be used.
    /// </returns>
    Task<LinkOutcome> ResetPasswordAsync(
            Guid accountId,
            string token,
            string newPassword,
            CancellationToken cancellationToken);
}
