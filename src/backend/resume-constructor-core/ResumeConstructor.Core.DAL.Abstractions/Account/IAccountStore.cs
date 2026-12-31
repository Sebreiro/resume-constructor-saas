using System;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.DAL.Abstractions.Outbox;

namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// Stores the accounts of the product, with what has to exist beside an account: its consents and the e-mails
/// queued for it. It also makes the tokens of the links that are sent to an account. No answer of the port holds
/// a password hash or a security stamp.
/// </summary>
public interface IAccountStore
{
    /// <summary>
    /// Makes an account with the given id, address, language and time, and stores its password as a hash. With
    /// the account it stores one consent per given document, accepted at the time the account is made, and it
    /// queues the e-mail that verifies the address, in the language of the account, due at once. The account,
    /// its consents and the queued e-mail are stored together: all of them exist afterwards, or none. One
    /// address has one account, in any letter case: an address that already has an account is an answer, not an
    /// error, and nothing is stored for it.
    /// </summary>
    /// <param name="account">The values of the new account.</param>
    /// <param name="cancellationToken">A token that cancels the call before the account is made.</param>
    /// <returns>
    /// A task whose result is true when the account was made, and false when the address already has an account.
    /// </returns>
    Task<bool> CreateAsync(NewAccountDto account, CancellationToken cancellationToken);

    /// <summary>
    /// Finds the account of an address. The blanks around the address are ignored, and the letter case of the
    /// address does not matter.
    /// </summary>
    /// <param name="email">The e-mail address to look for.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result is the account, or nothing when the address has no account.</returns>
    Task<AccountDto?> FindByEmailAsync(string email, CancellationToken cancellationToken);

    /// <summary>Finds an account by its id.</summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result is the account, or nothing when no account has the id.</returns>
    Task<AccountDto?> FindByIdAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>
    /// Changes the language an account reads its e-mails in. The code is stored as given; its rules are checked
    /// by the caller.
    /// </summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="language">The code of the new language.</param>
    /// <param name="cancellationToken">A token that cancels the call before the language is stored.</param>
    /// <returns>
    /// A task whose result is true when the language was stored, and false when no account has the id.
    /// </returns>
    Task<bool> SetLanguageAsync(Guid accountId, string language, CancellationToken cancellationToken);

    /// <summary>
    /// Queues an e-mail of one kind for an account, in the language of the account, due at once, unless an
    /// e-mail of that kind was queued for the account less than the given interval ago. A request inside the
    /// interval is an answer, not an error, and queues nothing. Each kind has its own interval: an e-mail of one
    /// kind does not hold back an e-mail of another kind. An interval of zero always queues.
    /// </summary>
    /// <param name="accountId">The id of the account the e-mail is for.</param>
    /// <param name="kind">The kind of the e-mail.</param>
    /// <param name="minimumInterval">
    /// The least time between two queued e-mails of that kind for the account.
    /// </param>
    /// <param name="cancellationToken">A token that cancels the call before the e-mail is queued.</param>
    /// <returns>
    /// A task whose result is true when the e-mail was queued, and false when the last e-mail of that kind is
    /// younger than the interval or no account has the id.
    /// </returns>
    Task<bool> QueueMailAsync(
            Guid accountId,
            MailKind kind,
            TimeSpan minimumInterval,
            CancellationToken cancellationToken);

    /// <summary>
    /// Makes a token for the link that verifies the address of an account. The token holds only letters, digits,
    /// hyphens and underscores, so it can stand in the fragment of an address as it is. It is made for this call
    /// and returned to the caller only: nothing stores it.
    /// </summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result is the token, or nothing when no account has the id.</returns>
    Task<string?> CreateEmailVerificationTokenAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>
    /// Makes a token for the link that sets a new password of an account. The token holds only letters, digits,
    /// hyphens and underscores, so it can stand in the fragment of an address as it is. It is made for this call
    /// and returned to the caller only: nothing stores it.
    /// </summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>A task whose result is the token, or nothing when no account has the id.</returns>
    Task<string?> CreatePasswordResetTokenAsync(Guid accountId, CancellationToken cancellationToken);
}
