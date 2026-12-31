namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// The answer of a change of the ways into an account: the outcome, and the security stamp the account has after
/// the change. The stamp is given only when the change was made; every other answer holds nothing of an account.
/// </summary>
public sealed class LoginChangeResultDto
{
    /// <summary>Initializes a new instance of the <see cref="LoginChangeResultDto"/> class.</summary>
    /// <param name="outcome">What the change gave.</param>
    /// <param name="securityStamp">
    /// The security stamp of the account after the change when the change was made; otherwise nothing.
    /// </param>
    public LoginChangeResultDto(LoginChangeOutcome outcome, string? securityStamp)
    {
        Outcome = outcome;
        SecurityStamp = securityStamp;
    }

    /// <summary>Gets what the change gave.</summary>
    public LoginChangeOutcome Outcome { get; private set; }

    /// <summary>
    /// Gets the security stamp of the account after the change when the change was made; otherwise nothing.
    /// Every change of the ways in gives the account a new stamp, so a session that holds an older stamp has
    /// ended, and the caller that keeps its own session issues it again with this stamp.
    /// </summary>
    public string? SecurityStamp { get; private set; }
}
