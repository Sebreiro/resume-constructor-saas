namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// How a change of the ways to sign in to an account ended. A way in is a password or a link to a Google
/// account. Only <see cref="Done"/> changed something; every other outcome left the account as it was.
/// </summary>
public enum WayInChangeOutcome
{
    /// <summary>Not an outcome. No change ends with it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>
    /// The change is stored, and the account has a new security stamp, which the result holds. Every session
    /// that holds an older stamp has ended.
    /// </summary>
    Done = 1,

    /// <summary>A value of the request breaks a rule; the result names the field. Nothing was stored.</summary>
    Invalid = 2,

    /// <summary>No account has the id, so nothing was stored.</summary>
    AccountMissing = 3,

    /// <summary>
    /// The way in is the last one of the account, so it was not removed: the account would have been left
    /// without a password and without a Google link.
    /// </summary>
    LastWayIn = 4,

    /// <summary>The account already has a password, so none was added and the password it has is kept.</summary>
    PasswordAlreadySet = 5,

    /// <summary>
    /// The account does not have the way in that was to be removed, so the state that was asked for holds
    /// already. Nothing was stored, and the account keeps its security stamp.
    /// </summary>
    NothingToRemove = 6,

    /// <summary>
    /// The security stamp of the session that asked is not the one the account has now, so that session has
    /// ended, as after a password reset. Nothing was stored.
    /// </summary>
    SessionOutdated = 7,
}
