using System;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// The use cases of the ways to sign in to an account: which ways an account has, and the changes of them. A
/// way in is a password or a link to a Google account; the link of a reset e-mail is not one. The caller reads
/// the id of the account and the security stamp from the session and passes both in. A change that a session
/// with an outdated stamp asks for stores nothing and ends as <see cref="WayInChangeOutcome.SessionOutdated"/>,
/// so a session that a password reset ended changes no way in; a change that the ways in themselves refuse ends
/// with that reason, whatever the stamp. No change leaves an account without a way in, no change replaces a
/// password the account has, and every change that is made gives the account a new security stamp. The port
/// makes no session, ends none and sends no e-mail.
/// </summary>
public interface ISignInMethodsService
{
    /// <summary>Tells the ways to sign in that an account has now.</summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>
    /// A task whose result tells whether the account has a password and whether it is linked to a Google
    /// account, or nothing when no account has the id.
    /// </returns>
    Task<SignInMethodsResultDto?> GetAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>
    /// Gives a password to an account that has none. The password is checked first, with the length rule of a
    /// sign-up: a password that breaks it stores nothing and ends as <see cref="WayInChangeOutcome.Invalid"/>
    /// with one field error on the new password. Nothing is judged about its content, and it is stored as it
    /// was given, with any blank at its ends. An account that has a password keeps it, and the change ends as
    /// <see cref="WayInChangeOutcome.PasswordAlreadySet"/>: a password that exists changes only through a reset
    /// link. An id without an account ends as <see cref="WayInChangeOutcome.AccountMissing"/>. Otherwise the
    /// password is stored and the change ends as <see cref="WayInChangeOutcome.Done"/> with the new security
    /// stamp of the account.
    /// </summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="securityStamp">The security stamp the session of the caller was made with.</param>
    /// <param name="newPassword">The password the account gets.</param>
    /// <param name="cancellationToken">A token that cancels the call before the password is stored.</param>
    /// <returns>A task whose result says how the change ended, with what belongs to that outcome.</returns>
    Task<WayInChangeResultDto> SetPasswordAsync(
            Guid accountId,
            string securityStamp,
            string newPassword,
            CancellationToken cancellationToken);

    /// <summary>
    /// Removes the password of an account, so that it opens only through its Google link. An account that has
    /// no password is left as it is, and the change ends as <see cref="WayInChangeOutcome.NothingToRemove"/>:
    /// the state that was asked for holds already. An account that has a password and no Google link keeps the
    /// password, and the change ends as <see cref="WayInChangeOutcome.LastWayIn"/>, because the password is its
    /// last way in. An id without an account ends as <see cref="WayInChangeOutcome.AccountMissing"/>. Otherwise
    /// the password is removed and the change ends as <see cref="WayInChangeOutcome.Done"/> with the new
    /// security stamp of the account.
    /// </summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="securityStamp">The security stamp the session of the caller was made with.</param>
    /// <param name="cancellationToken">A token that cancels the call before the password is removed.</param>
    /// <returns>A task whose result says how the change ended, with what belongs to that outcome.</returns>
    Task<WayInChangeResultDto> RemovePasswordAsync(
            Guid accountId,
            string securityStamp,
            CancellationToken cancellationToken);

    /// <summary>
    /// Removes the link of an account to its Google account, so that it opens only through its password. An
    /// account that has no Google link is left as it is, and the change ends as
    /// <see cref="WayInChangeOutcome.NothingToRemove"/>: the state that was asked for holds already. An account
    /// that has a Google link and no password keeps the link, and the change ends as
    /// <see cref="WayInChangeOutcome.LastWayIn"/>, because the link is its last way in. An id without an
    /// account ends as <see cref="WayInChangeOutcome.AccountMissing"/>. Otherwise the link is removed and the
    /// change ends as <see cref="WayInChangeOutcome.Done"/> with the new security stamp of the account. The
    /// Google account is then linked to no account, so it can be connected again, to this account or to another.
    /// </summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="securityStamp">The security stamp the session of the caller was made with.</param>
    /// <param name="cancellationToken">A token that cancels the call before the link is removed.</param>
    /// <returns>A task whose result says how the change ended, with what belongs to that outcome.</returns>
    Task<WayInChangeResultDto> DisconnectGoogleAsync(
            Guid accountId,
            string securityStamp,
            CancellationToken cancellationToken);
}
