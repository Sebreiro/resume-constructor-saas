using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>Makes an account for a visitor who signs up.</summary>
public interface ISignUpService
{
    /// <summary>
    /// Makes an account for the address of the command, without the blanks around it. The id of the account is
    /// a version 7 Guid of the current time. When the address already has an account, in any letter case,
    /// nothing changes, and the call ends the same way.
    /// </summary>
    /// <param name="command">What the visitor gave to sign up.</param>
    /// <param name="cancellationToken">A token that cancels the sign-up.</param>
    /// <returns>A task that completes when the sign-up is done.</returns>
    Task SignUpAsync(SignUpCommandDto command, CancellationToken cancellationToken);
}
