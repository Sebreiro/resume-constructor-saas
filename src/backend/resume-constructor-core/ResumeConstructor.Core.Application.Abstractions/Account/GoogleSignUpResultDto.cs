using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// How a sign-up with Google ended, and what belongs to that outcome alone: the broken rules of a sign-up that
/// is <see cref="GoogleSignUpOutcome.Invalid"/>, and the id and the security stamp of the account of one that
/// is <see cref="GoogleSignUpOutcome.Created"/>. Every other result holds the outcome and nothing else.
/// </summary>
public sealed class GoogleSignUpResultDto
{
    /// <summary>Initializes a new instance of the <see cref="GoogleSignUpResultDto"/> class.</summary>
    /// <param name="outcome">How the sign-up ended.</param>
    /// <param name="errors">
    /// The broken rules, in the order of the fields of the form, when the outcome is
    /// <see cref="GoogleSignUpOutcome.Invalid"/>; otherwise an empty list.
    /// </param>
    /// <param name="accountId">
    /// The id of the new account when the outcome is <see cref="GoogleSignUpOutcome.Created"/>; otherwise
    /// nothing.
    /// </param>
    /// <param name="securityStamp">
    /// The security stamp of the new account when the outcome is <see cref="GoogleSignUpOutcome.Created"/>;
    /// otherwise nothing.
    /// </param>
    public GoogleSignUpResultDto(
            GoogleSignUpOutcome outcome,
            IReadOnlyList<FieldErrorDto> errors,
            Guid? accountId,
            string? securityStamp)
    {
        Outcome = outcome;
        Errors = errors;
        AccountId = accountId;
        SecurityStamp = securityStamp;
    }

    /// <summary>Gets how the sign-up ended.</summary>
    public GoogleSignUpOutcome Outcome { get; private set; }

    /// <summary>
    /// Gets the broken rules, in the order of the fields of the form, when the outcome is
    /// <see cref="GoogleSignUpOutcome.Invalid"/>; otherwise an empty list.
    /// </summary>
    public IReadOnlyList<FieldErrorDto> Errors { get; private set; }

    /// <summary>
    /// Gets the id of the new account when the outcome is <see cref="GoogleSignUpOutcome.Created"/>; otherwise
    /// nothing.
    /// </summary>
    public Guid? AccountId { get; private set; }

    /// <summary>
    /// Gets the security stamp of the new account when the outcome is
    /// <see cref="GoogleSignUpOutcome.Created"/>; otherwise nothing. The caller writes it into the session.
    /// </summary>
    public string? SecurityStamp { get; private set; }
}
