using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// How a sign-up ended, and for a sign-up that breaks rules the broken rules. It tells nothing about the address:
/// a sign-up for an address that already has an account ends like one for a new address.
/// </summary>
public sealed class SignUpResultDto
{
    /// <summary>Initializes a new instance of the <see cref="SignUpResultDto"/> class.</summary>
    /// <param name="outcome">How the sign-up ended.</param>
    /// <param name="errors">
    /// The broken rules, in the order of the fields of the form, when the outcome is
    /// <see cref="SignUpOutcome.Invalid"/>; otherwise an empty list.
    /// </param>
    public SignUpResultDto(SignUpOutcome outcome, IReadOnlyList<FieldErrorDto> errors)
    {
        Outcome = outcome;
        Errors = errors;
    }

    /// <summary>Gets how the sign-up ended.</summary>
    public SignUpOutcome Outcome { get; private set; }

    /// <summary>
    /// Gets the broken rules, in the order of the fields of the form, when the outcome is
    /// <see cref="SignUpOutcome.Invalid"/>; otherwise an empty list.
    /// </summary>
    public IReadOnlyList<FieldErrorDto> Errors { get; private set; }
}
