using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// How a sign-in ended, and what belongs to that outcome alone: the empty fields of a sign-in that is
/// <see cref="SignInOutcome.Invalid"/>, and the id and the security stamp of the account of one that is
/// <see cref="SignInOutcome.SignedIn"/>. Every other result holds nothing of an account, so a result for an
/// address without an account, a result for a wrong password and a result for a locked account are equal in
/// every member.
/// </summary>
public sealed class SignInResultDto
{
    /// <summary>Initializes a new instance of the <see cref="SignInResultDto"/> class.</summary>
    /// <param name="outcome">How the sign-in ended.</param>
    /// <param name="errors">
    /// The empty fields, in the order of the form, when the outcome is <see cref="SignInOutcome.Invalid"/>;
    /// otherwise an empty list.
    /// </param>
    /// <param name="accountId">
    /// The id of the account when the outcome is <see cref="SignInOutcome.SignedIn"/>; otherwise nothing.
    /// </param>
    /// <param name="securityStamp">
    /// The security stamp of the account when the outcome is <see cref="SignInOutcome.SignedIn"/>; otherwise
    /// nothing.
    /// </param>
    public SignInResultDto(
            SignInOutcome outcome,
            IReadOnlyList<FieldErrorDto> errors,
            Guid? accountId,
            string? securityStamp)
    {
        Outcome = outcome;
        Errors = errors;
        AccountId = accountId;
        SecurityStamp = securityStamp;
    }

    /// <summary>Gets how the sign-in ended.</summary>
    public SignInOutcome Outcome { get; private set; }

    /// <summary>
    /// Gets the empty fields, in the order of the form, when the outcome is <see cref="SignInOutcome.Invalid"/>;
    /// otherwise an empty list.
    /// </summary>
    public IReadOnlyList<FieldErrorDto> Errors { get; private set; }

    /// <summary>
    /// Gets the id of the account when the outcome is <see cref="SignInOutcome.SignedIn"/>; otherwise nothing.
    /// </summary>
    public Guid? AccountId { get; private set; }

    /// <summary>
    /// Gets the security stamp of the account when the outcome is <see cref="SignInOutcome.SignedIn"/>;
    /// otherwise nothing. The stamp changes when the password of the account is set again, so a session that
    /// holds an older stamp has ended.
    /// </summary>
    public string? SecurityStamp { get; private set; }
}
