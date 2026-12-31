using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>Makes an account for a visitor who signs up.</summary>
public interface ISignUpService
{
    /// <summary>
    /// Checks the sign-up and, when it keeps every rule, makes an account for the address of the command, without
    /// the blanks around it. The rules of the fields are checked first, in the order of the form: the address,
    /// the password, the acceptance of the two documents and the language code; a sign-up that breaks one stores
    /// nothing and ends as <see cref="SignUpOutcome.Invalid"/> with every broken rule. Then the version names of
    /// the two documents are compared with the current ones; a sign-up that names another version stores nothing
    /// and ends as <see cref="SignUpOutcome.DocumentsChanged"/>. Otherwise the account is made, with an id that
    /// is a version 7 Guid of the current time. When the address already has an account, in any letter case,
    /// that account is not changed, and the sign-up ends as <see cref="SignUpOutcome.Accepted"/> all the same.
    /// </summary>
    /// <param name="command">What the visitor gave to sign up.</param>
    /// <param name="cancellationToken">A token that cancels the sign-up.</param>
    /// <returns>A task whose result says how the sign-up ended.</returns>
    Task<SignUpResultDto> SignUpAsync(SignUpCommandDto command, CancellationToken cancellationToken);
}
