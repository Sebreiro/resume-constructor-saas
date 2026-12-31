using System;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.DAL.Abstractions.Account;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// The sign-in port of the data access layer. It answers nothing yet: the check of a password, the lockout and
/// the security stamp follow.
/// </summary>
internal sealed class AccountSignInStore : IAccountSignInStore
{
    /// <inheritdoc />
    public Task<PasswordCheckResultDto> CheckPasswordAsync(
            string email,
            string password,
            CancellationToken cancellationToken)
    {
        return Task.FromResult(
                result: new PasswordCheckResultDto(
                        outcome: PasswordCheckOutcome.Unknown,
                        accountId: null,
                        securityStamp: null,
                        lockedFor: null));
    }

    /// <inheritdoc />
    public Task<string?> GetSecurityStampAsync(Guid accountId, CancellationToken cancellationToken)
    {
        return Task.FromResult<string?>(result: null);
    }
}
