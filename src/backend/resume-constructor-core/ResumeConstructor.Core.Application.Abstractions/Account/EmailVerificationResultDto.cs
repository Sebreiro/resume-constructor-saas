using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// How a request about the verification of an e-mail address ended, and for a request that breaks rules the
/// broken rules. It holds nothing of an account: no id, no address and no word on whether an address is known
/// or verified.
/// </summary>
public sealed class EmailVerificationResultDto
{
    /// <summary>Initializes a new instance of the <see cref="EmailVerificationResultDto"/> class.</summary>
    /// <param name="outcome">How the request ended.</param>
    /// <param name="errors">
    /// The broken rules when the outcome is <see cref="EmailVerificationOutcome.Invalid"/>; otherwise an empty
    /// list.
    /// </param>
    public EmailVerificationResultDto(EmailVerificationOutcome outcome, IReadOnlyList<FieldErrorDto> errors)
    {
        Outcome = outcome;
        Errors = errors;
    }

    /// <summary>Gets how the request ended.</summary>
    public EmailVerificationOutcome Outcome { get; private set; }

    /// <summary>
    /// Gets the broken rules when the outcome is <see cref="EmailVerificationOutcome.Invalid"/>; otherwise an
    /// empty list.
    /// </summary>
    public IReadOnlyList<FieldErrorDto> Errors { get; private set; }
}
