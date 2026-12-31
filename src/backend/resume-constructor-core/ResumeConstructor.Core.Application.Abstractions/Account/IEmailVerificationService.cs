using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// The use cases of the verification of an e-mail address. Neither signs anybody in: after the address is
/// verified the user signs in with the password.
/// </summary>
public interface IEmailVerificationService
{
    /// <summary>
    /// Verifies the address of an account with the account id and the token of its verification link, both as
    /// they came with a request. The id is a text on purpose: a text that is no id is a wrong link like any
    /// other. The right link ends as <see cref="EmailVerificationOutcome.Done"/>, also when it is used again
    /// within its lifetime. Every link that cannot be used ends as
    /// <see cref="EmailVerificationOutcome.LinkInvalid"/>, whatever is wrong with it, and changes nothing.
    /// </summary>
    /// <param name="accountId">The account id of the link, as it came with the request.</param>
    /// <param name="token">The token of the link, as it came with the request.</param>
    /// <param name="cancellationToken">A token that cancels the call before the address is verified.</param>
    /// <returns>A task whose result says how the use of the link ended.</returns>
    Task<EmailVerificationResultDto> VerifyAsync(string accountId, string token, CancellationToken cancellationToken);
}
