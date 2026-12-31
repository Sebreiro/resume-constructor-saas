using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>Stores the accounts of the product.</summary>
public interface IAccountStore
{
    /// <summary>
    /// Makes an account with the given id, address, language and time, and stores its password as a hash. One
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
