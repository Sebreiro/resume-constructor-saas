namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// How a step of a connect ended. A connect links a Google account to the account of a signed-in user. Only
/// <see cref="Connected"/> with a security stamp stored something; every other outcome left every account as it
/// was.
/// </summary>
public enum GoogleConnectOutcome
{
    /// <summary>Not an outcome. No step ends with it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>
    /// The account may start a connect: it exists and has no Google link. Only the check before a connect ends
    /// with it, and it stores nothing.
    /// </summary>
    Allowed = 1,

    /// <summary>
    /// The account is linked to the Google account. When the link was stored now, the result holds the new
    /// security stamp of the account. When the account already had the link to this same Google account, the
    /// result holds no stamp and nothing was changed.
    /// </summary>
    Connected = 2,

    /// <summary>The account already has a Google link, so it may not start a connect.</summary>
    AlreadyConnected = 3,

    /// <summary>Another account is linked to the Google account, so it was not linked to this one.</summary>
    GoogleInUse = 4,

    /// <summary>No account has the id, so nothing was stored.</summary>
    AccountMissing = 5,

    /// <summary>
    /// The connect failed: the identity provider did not vouch for a person, or the account is linked to
    /// another Google account by now. Nothing was stored.
    /// </summary>
    Failed = 6,

    /// <summary>
    /// The security stamp of the session that asked is not the one the account has now, so that session has
    /// ended, as after a password reset. Nothing was stored.
    /// </summary>
    SessionOutdated = 7,
}
