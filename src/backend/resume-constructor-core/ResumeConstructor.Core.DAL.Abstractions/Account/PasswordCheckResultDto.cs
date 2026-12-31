using System;

namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// The answer of a check of an address and a password: the outcome, and what belongs to that outcome alone. The
/// id and the security stamp of the account are given only when the check accepted the password. Every other
/// answer holds nothing of an account, so an answer for an address without an account, an answer for a wrong
/// password and an answer for a locked account are equal in every member.
/// </summary>
public sealed class PasswordCheckResultDto
{
    /// <summary>Initializes a new instance of the <see cref="PasswordCheckResultDto"/> class.</summary>
    /// <param name="outcome">What the check found.</param>
    /// <param name="accountId">The id of the account when the password was accepted; otherwise nothing.</param>
    /// <param name="securityStamp">
    /// The security stamp of the account when the password was accepted; otherwise nothing.
    /// </param>
    public PasswordCheckResultDto(PasswordCheckOutcome outcome, Guid? accountId, string? securityStamp)
    {
        Outcome = outcome;
        AccountId = accountId;
        SecurityStamp = securityStamp;
    }

    /// <summary>Gets what the check found.</summary>
    public PasswordCheckOutcome Outcome { get; private set; }

    /// <summary>Gets the id of the account when the password was accepted; otherwise nothing.</summary>
    public Guid? AccountId { get; private set; }

    /// <summary>
    /// Gets the security stamp of the account when the password was accepted; otherwise nothing. The stamp
    /// changes when the password of the account is set again, so a session that holds an older stamp has ended.
    /// </summary>
    public string? SecurityStamp { get; private set; }
}
