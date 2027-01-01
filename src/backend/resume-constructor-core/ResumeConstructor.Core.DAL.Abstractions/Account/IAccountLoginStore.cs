using System;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// Stores the ways into an account and changes them. A way in is a password or a link to an account at an
/// identity provider; the link holds the name of the provider and the subject, which is the identifier the
/// provider gives its account, and nothing else of that account. An account is found by a link only through the
/// provider name and the subject, never through an e-mail address. One account at a provider is linked to at
/// most one account, and one account has at most one link per provider. Every change that is made gives the
/// account a new security stamp and answers it, so every session that holds an older stamp ends. Every change
/// is asked for with the security stamp of the session that wants it. When the account has another stamp at the
/// moment of the write, as after a password reset, nothing is stored and the answer is
/// <see cref="LoginChangeOutcome.SessionOutdated"/>. A change that the ways in themselves refuse is answered
/// with that reason, whatever the stamp. No member leaves an account without a password and without a link. No
/// member signs anybody in.
/// </summary>
public interface IAccountLoginStore
{
    /// <summary>
    /// Finds the account that is linked to an account at an identity provider. The subject is compared exactly,
    /// as the provider sent it: another letter case or a blank around it is another subject. An e-mail address
    /// is never a subject, so the address of an account finds nothing.
    /// </summary>
    /// <param name="provider">The name of the identity provider, one of <see cref="AccountLoginProviders"/>.</param>
    /// <param name="providerKey">The subject: the identifier the provider gives its account.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result is the linked account, or nothing when no account holds the link.</returns>
    Task<AccountDto?> FindByLoginAsync(string provider, string providerKey, CancellationToken cancellationToken);

    /// <summary>Tells the ways into an account as they are stored now.</summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="provider">The name of the identity provider whose link is asked for.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>
    /// A task whose result tells whether the account has a password and whether it has a link of the provider,
    /// or nothing when no account has the id.
    /// </returns>
    Task<SignInMethodsDto?> GetSignInMethodsAsync(Guid accountId, string provider, CancellationToken cancellationToken);

    /// <summary>
    /// Links an account to an account at an identity provider. The link and the new security stamp are stored
    /// together, or nothing is. An account that already has a link of the provider is answered
    /// <see cref="LoginChangeOutcome.AlreadyLinked"/>, also when the same subject is given again and when a
    /// second link arrives at the same moment as the first. A subject that another account holds is answered
    /// <see cref="LoginChangeOutcome.KeyInUse"/>. The caller refuses a subject of more than 255 characters
    /// before the call.
    /// </summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="provider">The name of the identity provider, one of <see cref="AccountLoginProviders"/>.</param>
    /// <param name="providerKey">The subject: the identifier the provider gives its account.</param>
    /// <param name="securityStamp">The security stamp of the session that asks for the change.</param>
    /// <param name="cancellationToken">A token that cancels the call before the link is stored.</param>
    /// <returns>
    /// A task whose result is <see cref="LoginChangeOutcome.Done"/> with the new security stamp, or the outcome
    /// that tells why nothing was stored.
    /// </returns>
    Task<LoginChangeResultDto> AddLoginAsync(
            Guid accountId,
            string provider,
            string providerKey,
            string securityStamp,
            CancellationToken cancellationToken);

    /// <summary>
    /// Removes the link of an account to an identity provider. An account that has no link of the provider is
    /// answered <see cref="LoginChangeOutcome.NotLinked"/>. An account that has no password keeps its link and is
    /// answered <see cref="LoginChangeOutcome.WouldLeaveNoWayIn"/>, also when its password is removed at the
    /// same moment.
    /// </summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="provider">The name of the identity provider, one of <see cref="AccountLoginProviders"/>.</param>
    /// <param name="securityStamp">The security stamp of the session that asks for the change.</param>
    /// <param name="cancellationToken">A token that cancels the call before the link is removed.</param>
    /// <returns>
    /// A task whose result is <see cref="LoginChangeOutcome.Done"/> with the new security stamp, or the outcome
    /// that tells why nothing was removed.
    /// </returns>
    Task<LoginChangeResultDto> RemoveLoginAsync(
            Guid accountId,
            string provider,
            string securityStamp,
            CancellationToken cancellationToken);

    /// <summary>
    /// Gives a password to an account that has none. An account that has a password keeps it and is answered
    /// <see cref="LoginChangeOutcome.PasswordAlreadySet"/>. The rules of a password are checked by the caller
    /// before the call.
    /// </summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="password">The password of the account.</param>
    /// <param name="securityStamp">The security stamp of the session that asks for the change.</param>
    /// <param name="cancellationToken">A token that cancels the call before the password is stored.</param>
    /// <returns>
    /// A task whose result is <see cref="LoginChangeOutcome.Done"/> with the new security stamp, or the outcome
    /// that tells why nothing was stored.
    /// </returns>
    Task<LoginChangeResultDto> AddPasswordAsync(
            Guid accountId,
            string password,
            string securityStamp,
            CancellationToken cancellationToken);

    /// <summary>
    /// Removes the password of an account. An account that has no password is answered
    /// <see cref="LoginChangeOutcome.PasswordNotSet"/>. An account that has no link of
    /// <see cref="AccountLoginProviders.Google"/> keeps its password and is answered
    /// <see cref="LoginChangeOutcome.WouldLeaveNoWayIn"/>, also when its link is removed at the same moment.
    /// </summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="securityStamp">The security stamp of the session that asks for the change.</param>
    /// <param name="cancellationToken">A token that cancels the call before the password is removed.</param>
    /// <returns>
    /// A task whose result is <see cref="LoginChangeOutcome.Done"/> with the new security stamp, or the outcome
    /// that tells why nothing was removed.
    /// </returns>
    Task<LoginChangeResultDto> RemovePasswordAsync(
            Guid accountId,
            string securityStamp,
            CancellationToken cancellationToken);
}
