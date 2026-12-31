using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>Stores the accounts of the product, with what has to exist beside an account.</summary>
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
}
