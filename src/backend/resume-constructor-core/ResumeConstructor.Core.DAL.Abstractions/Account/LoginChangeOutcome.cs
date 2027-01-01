namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// What a change of the ways into an account gave. A way in is a password or a link to an account at an identity
/// provider. Only <see cref="Done"/> changed something; every other answer left the account as it was.
/// </summary>
public enum LoginChangeOutcome
{
    /// <summary>Not a valid value. No change answers it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>The change is stored, and the account has a new security stamp.</summary>
    Done = 1,

    /// <summary>No account has the id.</summary>
    AccountMissing = 2,

    /// <summary>The account already has a link of this provider, so no second one was added.</summary>
    AlreadyLinked = 3,

    /// <summary>Another account holds the link to this account at the provider, so it was not added.</summary>
    KeyInUse = 4,

    /// <summary>The account has no link of this provider, so there was none to remove.</summary>
    NotLinked = 5,

    /// <summary>The account already has a password, so none was added.</summary>
    PasswordAlreadySet = 6,

    /// <summary>The account has no password, so there was none to remove.</summary>
    PasswordNotSet = 7,

    /// <summary>
    /// The removal would have left the account without a password and without a link, so nothing was removed.
    /// </summary>
    WouldLeaveNoWayIn = 8,

    /// <summary>
    /// The security stamp of the caller is not the one the account has now, so the session that asked has ended
    /// and nothing was stored.
    /// </summary>
    SessionOutdated = 9,
}
