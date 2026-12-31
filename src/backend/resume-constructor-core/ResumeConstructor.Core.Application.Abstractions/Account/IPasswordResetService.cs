using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// The use cases of a password reset. They sign nobody in: after a reset the user signs in with the new
/// password.
/// </summary>
public interface IPasswordResetService
{
    /// <summary>
    /// Takes the request of a user who forgot the password and asks for the e-mail with the reset link. The
    /// blanks around the address are ignored, and its letter case does not matter. An empty address, or a text
    /// that is not an address, ends as <see cref="PasswordResetOutcome.Invalid"/> with one error on the address,
    /// and no account is looked at. Every address shaped like one ends as
    /// <see cref="PasswordResetOutcome.Done"/>, so the outcome tells nothing about the address: an account,
    /// whether its address is verified or not, gets the e-mail, at most once in the mail interval of an
    /// account, and an address without an account gets nothing.
    /// </summary>
    /// <param name="email">The e-mail address the caller gave.</param>
    /// <param name="cancellationToken">A token that cancels the call before an e-mail is queued.</param>
    /// <returns>A task whose result says how the request ended.</returns>
    Task<PasswordResetResultDto> RequestAsync(string email, CancellationToken cancellationToken);

    /// <summary>
    /// Sets a new password of an account with the account id and the token of its reset link, both as they came
    /// with a request. The rules of a password are checked first: a new password that breaks one ends as
    /// <see cref="PasswordResetOutcome.Invalid"/> with one error on the new password, and the link is not
    /// touched, so it stays usable. The id is a text on purpose: a text that is no id is a wrong link like any
    /// other. The right link ends as <see cref="PasswordResetOutcome.Done"/> once: the password is set, the
    /// address is verified, a lock of the account is cleared, and the same link, every older link and every
    /// session of the account end. Every link that cannot be used ends as
    /// <see cref="PasswordResetOutcome.LinkInvalid"/>, whatever is wrong with it, and changes nothing.
    /// </summary>
    /// <param name="accountId">The account id of the link, as it came with the request.</param>
    /// <param name="token">The token of the link, as it came with the request.</param>
    /// <param name="newPassword">The new password of the account.</param>
    /// <param name="cancellationToken">A token that cancels the call before the password is set.</param>
    /// <returns>A task whose result says how the use of the link ended.</returns>
    Task<PasswordResetResultDto> ResetAsync(
            string accountId,
            string token,
            string newPassword,
            CancellationToken cancellationToken);
}
