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
}
