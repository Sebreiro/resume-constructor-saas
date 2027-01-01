namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// How a connect ended, and what belongs to one outcome alone: the new security stamp of the account when the
/// link was stored now. Every other result holds the outcome and nothing else, so it tells nothing of an
/// account and nothing of a Google account.
/// </summary>
public sealed class GoogleConnectResultDto
{
    /// <summary>Initializes a new instance of the <see cref="GoogleConnectResultDto"/> class.</summary>
    /// <param name="outcome">How the connect ended.</param>
    /// <param name="securityStamp">
    /// The security stamp the account has after the connect when the outcome is
    /// <see cref="GoogleConnectOutcome.Connected"/> and the link was stored now; otherwise nothing.
    /// </param>
    public GoogleConnectResultDto(GoogleConnectOutcome outcome, string? securityStamp)
    {
        Outcome = outcome;
        SecurityStamp = securityStamp;
    }

    /// <summary>Gets how the connect ended.</summary>
    public GoogleConnectOutcome Outcome { get; private set; }

    /// <summary>
    /// Gets the security stamp the account has after the connect when the outcome is
    /// <see cref="GoogleConnectOutcome.Connected"/> and the link was stored now; otherwise nothing. Every
    /// session that holds an older stamp has ended, so the caller that keeps the session of the request issues
    /// it again with this stamp.
    /// </summary>
    public string? SecurityStamp { get; private set; }
}
