using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using ResumeConstructor.Core.DAL.Abstractions.Account;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// The account port on Identity's user manager. The user manager hashes the password, writes the normalized
/// forms of the address and stores the account through the EF Core context of the request. No claim, login, role
/// or user-token method of the user manager is called: the model has no table for them.
/// </summary>
internal sealed class AccountStore : IAccountStore
{
    /// <summary>Initializes a new instance of the <see cref="AccountStore"/> class.</summary>
    /// <param name="userManager">Identity's user manager for an account.</param>
    public AccountStore(UserManager<Account> userManager)
    {
        _userManager = userManager;
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    /// Identity refused the account for a reason other than an address that already has one. The message holds
    /// the error codes of Identity and never the address or the password.
    /// </exception>
    public async Task<bool> CreateAsync(NewAccountDto account, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var entity = new Account(
                id: account.Id,
                email: account.Email,
                language: account.Language,
                createdAt: account.CreatedAt);

        IdentityResult result = await _userManager.CreateAsync(user: entity, password: account.Password);
        if (result.Succeeded)
        {
            return true;
        }

        string[] codes = [.. result.Errors.Select(selector: error => error.Code)];
        if (codes.Any(predicate: IsDuplicateAddress))
        {
            return false;
        }

        throw new InvalidOperationException(
                message: $"Identity did not make the account: {string.Join(separator: ", ", value: codes)}.");
    }

    private readonly UserManager<Account> _userManager;

    private static bool IsDuplicateAddress(string code)
    {
        return code is nameof(IdentityErrorDescriber.DuplicateEmail)
                or nameof(IdentityErrorDescriber.DuplicateUserName);
    }
}
