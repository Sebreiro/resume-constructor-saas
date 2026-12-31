using System;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// The use cases of a session: what it shows of its account, the change of the language of the account, and
/// whether the security stamp a session was made with is still the stamp of the account. The caller reads the id
/// of the account from the session and passes it in; the port makes no session and ends none.
/// </summary>
public interface ISessionService
{
    /// <summary>Tells what a session shows of its account.</summary>
    /// <param name="accountId">The id of the account of the session.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>
    /// A task whose result is the e-mail address and the language of the account, or nothing when no account has
    /// the id.
    /// </returns>
    Task<SessionAccountDto?> GetAsync(Guid accountId, CancellationToken cancellationToken);

    /// <summary>
    /// Changes the language of an account. The text has to be shaped like a language code: two or three
    /// lower-case letters, and after them nothing or one hyphen with two to eight letters or digits. A code of a
    /// language the product has no texts for is stored as given. A text of another shape ends as
    /// <see cref="SetLanguageOutcome.Invalid"/> with one field error on the language, and nothing is stored. An
    /// id without an account ends as <see cref="SetLanguageOutcome.AccountMissing"/>. A write that loses to
    /// another write of the same account is not tried again: the call throws, and nothing is stored.
    /// </summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="language">The code of the new language.</param>
    /// <param name="cancellationToken">A token that cancels the call before the language is stored.</param>
    /// <returns>A task whose result says how the change ended.</returns>
    /// <exception cref="InvalidOperationException">The store refused the write of the language.</exception>
    Task<SetLanguageResultDto> SetLanguageAsync(Guid accountId, string language, CancellationToken cancellationToken);

    /// <summary>
    /// Tells whether a security stamp is the stamp the account has now. The stamp of an account changes when its
    /// password is set again, so a session that holds an older stamp has ended.
    /// </summary>
    /// <param name="accountId">The id of the account.</param>
    /// <param name="securityStamp">The security stamp a session was made with.</param>
    /// <param name="cancellationToken">A token that cancels the call.</param>
    /// <returns>
    /// A task whose result is true when the stamp equals the stored one, compared ordinally, and false when it
    /// differs or no account has the id.
    /// </returns>
    Task<bool> IsStampCurrentAsync(Guid accountId, string securityStamp, CancellationToken cancellationToken);
}
