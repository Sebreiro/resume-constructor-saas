namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// What the use of a link that was sent to an account gave. A link that cannot be used has one answer, whatever
/// is wrong with it, so an answer never tells why.
/// </summary>
public enum LinkOutcome
{
    /// <summary>Not a valid value. No use of a link answers it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>The link was right, and what it is for is done and stored.</summary>
    Done = 1,

    /// <summary>
    /// The link cannot be used, and nothing was changed. The causes are one answer on purpose: no account has
    /// the id, the text is no token, the token belongs to another account or to the other kind of link, the
    /// token is older than its lifetime, or the token of a reset was used before.
    /// </summary>
    LinkInvalid = 2,
}
