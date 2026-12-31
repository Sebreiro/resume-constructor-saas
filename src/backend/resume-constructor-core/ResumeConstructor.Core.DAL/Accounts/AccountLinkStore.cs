using System;
using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.DAL.Abstractions.Account;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// The link port of the data access layer. It answers nothing yet: the use of a verification link and of a reset
/// link follows.
/// </summary>
internal sealed class AccountLinkStore : IAccountLinkStore
{
    /// <inheritdoc />
    public Task<LinkOutcome> ConfirmEmailAsync(Guid accountId, string token, CancellationToken cancellationToken)
    {
        return Task.FromResult(result: LinkOutcome.Unknown);
    }

    /// <inheritdoc />
    public Task<LinkOutcome> ResetPasswordAsync(
            Guid accountId,
            string token,
            string newPassword,
            CancellationToken cancellationToken)
    {
        return Task.FromResult(result: LinkOutcome.Unknown);
    }
}
