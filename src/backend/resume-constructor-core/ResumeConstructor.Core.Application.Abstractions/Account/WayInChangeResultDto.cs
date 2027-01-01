using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// How a change of the ways to sign in to an account ended, and what belongs to that outcome alone: the broken
/// rules of a change that is <see cref="WayInChangeOutcome.Invalid"/>, and the new security stamp of the
/// account of one that is <see cref="WayInChangeOutcome.Done"/>. Every other result holds the outcome and
/// nothing else.
/// </summary>
public sealed class WayInChangeResultDto
{
    /// <summary>Initializes a new instance of the <see cref="WayInChangeResultDto"/> class.</summary>
    /// <param name="outcome">How the change ended.</param>
    /// <param name="errors">
    /// The broken rules when the outcome is <see cref="WayInChangeOutcome.Invalid"/>; otherwise an empty list.
    /// </param>
    /// <param name="securityStamp">
    /// The security stamp the account has after the change when the outcome is
    /// <see cref="WayInChangeOutcome.Done"/>; otherwise nothing.
    /// </param>
    public WayInChangeResultDto(
            WayInChangeOutcome outcome,
            IReadOnlyList<FieldErrorDto> errors,
            string? securityStamp)
    {
        Outcome = outcome;
        Errors = errors;
        SecurityStamp = securityStamp;
    }

    /// <summary>Gets how the change ended.</summary>
    public WayInChangeOutcome Outcome { get; private set; }

    /// <summary>
    /// Gets the broken rules when the outcome is <see cref="WayInChangeOutcome.Invalid"/>; otherwise an empty
    /// list.
    /// </summary>
    public IReadOnlyList<FieldErrorDto> Errors { get; private set; }

    /// <summary>
    /// Gets the security stamp the account has after the change when the outcome is
    /// <see cref="WayInChangeOutcome.Done"/>; otherwise nothing. Every session that holds an older stamp has
    /// ended, so the caller that keeps the session of the request issues it again with this stamp.
    /// </summary>
    public string? SecurityStamp { get; private set; }
}
