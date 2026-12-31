using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// Keeps an account whose address is not verified from being kept by the person who made it. Such an account
/// belongs to nobody yet: whoever signed up with an address may not be the reader of its mailbox. The port has
/// the two changes that follow from it. A second sign-up with a password starts the sign-up again, so no password
/// of the account survives. A sign-up through an identity provider that vouches for the address replaces the
/// account whole. Each change is stored together or not at all. An account whose address is verified is never
/// changed and never replaced by a member of this port, and no member signs anybody in.
/// </summary>
public interface IAccountRestartStore
{
    /// <summary>
    /// Starts the sign-up of an account whose address is not verified again. It removes the stored password, so
    /// the account has none, and gives the account a new security stamp, so every verification link that was
    /// sent before stops working. It replaces the consents of the account with the given ones, accepted at the
    /// given time, and its language with the given one. It queues the e-mail that verifies the address, in the
    /// given language, due at once, unless one was queued for the account less than the given interval before
    /// the given time; the restart is made either way. An account that has no password any more is restarted
    /// in the same way. All of it is stored together, or nothing is.
    /// </summary>
    /// <param name="restart">The account to restart and the values of the sign-up that restarts it.</param>
    /// <param name="cancellationToken">A token that cancels the call before anything is stored.</param>
    /// <returns>
    /// A task whose result is true when the sign-up was started again, and false when no account has the id or
    /// the address of the account is verified; then nothing was changed.
    /// </returns>
    Task<bool> RestartSignUpAsync(RestartSignUpDto restart, CancellationToken cancellationToken);

    /// <summary>
    /// Makes an account that is linked to an account at an identity provider: its address is verified from the
    /// start, it has no password, it has one consent per given document, accepted at the time the account is
    /// made, and it has the link. No e-mail is queued for it. When an account whose address is not verified holds
    /// the address, that account is deleted whole, with its password, its consents, its queued e-mails and
    /// everything else stored for it, and the new account takes its place under the new id. The deletion, the
    /// account, its consents and its link are stored together: all of it, or nothing.
    /// </summary>
    /// <param name="account">The values of the new account and of its link.</param>
    /// <param name="cancellationToken">A token that cancels the call before anything is stored.</param>
    /// <returns>
    /// A task whose result tells whether the account was made; every other answer stored nothing, and left an
    /// account that held the address as it was.
    /// </returns>
    Task<LinkedAccountOutcome> CreateLinkedAsync(NewLinkedAccountDto account, CancellationToken cancellationToken);
}
