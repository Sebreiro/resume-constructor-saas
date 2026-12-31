using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// How a request about a password reset ended, and for a request that breaks rules the broken rules. It holds
/// nothing of an account: no id, no address and no word on whether an address is known.
/// </summary>
public sealed class PasswordResetResultDto
{
    /// <summary>Initializes a new instance of the <see cref="PasswordResetResultDto"/> class.</summary>
    /// <param name="outcome">How the request ended.</param>
    /// <param name="errors">
    /// The broken rules when the outcome is <see cref="PasswordResetOutcome.Invalid"/>; otherwise an empty list.
    /// </param>
    public PasswordResetResultDto(PasswordResetOutcome outcome, IReadOnlyList<FieldErrorDto> errors)
    {
        Outcome = outcome;
        Errors = errors;
    }

    /// <summary>Gets how the request ended.</summary>
    public PasswordResetOutcome Outcome { get; private set; }

    /// <summary>
    /// Gets the broken rules when the outcome is <see cref="PasswordResetOutcome.Invalid"/>; otherwise an empty
    /// list.
    /// </summary>
    public IReadOnlyList<FieldErrorDto> Errors { get; private set; }
}
