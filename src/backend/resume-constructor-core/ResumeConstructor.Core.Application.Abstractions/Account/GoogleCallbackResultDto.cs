using System;

namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// How a sign-in with Google ended, and what belongs to that outcome alone: the id and the security stamp of
/// the account of a sign-in that is <see cref="GoogleCallbackOutcome.SignedIn"/>, and the subject and the
/// address of the Google account of one that is <see cref="GoogleCallbackOutcome.SignUpPending"/>. Every other
/// result holds the outcome and nothing else, so it tells nothing of an account.
/// </summary>
public sealed class GoogleCallbackResultDto
{
    /// <summary>Initializes a new instance of the <see cref="GoogleCallbackResultDto"/> class.</summary>
    /// <param name="outcome">How the sign-in ended.</param>
    /// <param name="accountId">
    /// The id of the linked account when the outcome is <see cref="GoogleCallbackOutcome.SignedIn"/>; otherwise
    /// nothing.
    /// </param>
    /// <param name="securityStamp">
    /// The security stamp of the linked account when the outcome is
    /// <see cref="GoogleCallbackOutcome.SignedIn"/>; otherwise nothing.
    /// </param>
    /// <param name="subject">
    /// The subject of the Google account when the outcome is <see cref="GoogleCallbackOutcome.SignUpPending"/>;
    /// otherwise nothing.
    /// </param>
    /// <param name="email">
    /// The address Google reports when the outcome is <see cref="GoogleCallbackOutcome.SignUpPending"/>;
    /// otherwise nothing.
    /// </param>
    public GoogleCallbackResultDto(
            GoogleCallbackOutcome outcome,
            Guid? accountId,
            string? securityStamp,
            string? subject,
            string? email)
    {
        Outcome = outcome;
        AccountId = accountId;
        SecurityStamp = securityStamp;
        Subject = subject;
        Email = email;
    }

    /// <summary>Gets how the sign-in ended.</summary>
    public GoogleCallbackOutcome Outcome { get; private set; }

    /// <summary>
    /// Gets the id of the linked account when the outcome is <see cref="GoogleCallbackOutcome.SignedIn"/>;
    /// otherwise nothing.
    /// </summary>
    public Guid? AccountId { get; private set; }

    /// <summary>
    /// Gets the security stamp of the linked account when the outcome is
    /// <see cref="GoogleCallbackOutcome.SignedIn"/>; otherwise nothing. The caller writes it into the session.
    /// </summary>
    public string? SecurityStamp { get; private set; }

    /// <summary>
    /// Gets the subject of the Google account, the identifier Google gives it, when the outcome is
    /// <see cref="GoogleCallbackOutcome.SignUpPending"/>; otherwise nothing. The caller keeps it for the
    /// browser until the sign-up ends and writes it to no log.
    /// </summary>
    public string? Subject { get; private set; }

    /// <summary>
    /// Gets the address Google reports for its account when the outcome is
    /// <see cref="GoogleCallbackOutcome.SignUpPending"/>; otherwise nothing.
    /// </summary>
    public string? Email { get; private set; }
}
