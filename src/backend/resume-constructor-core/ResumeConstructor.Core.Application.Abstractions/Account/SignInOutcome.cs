namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>
/// How a sign-in ended. No value tells an address that has no account from a wrong password: both are
/// <see cref="InvalidCredentials"/>.
/// </summary>
public enum SignInOutcome
{
    /// <summary>Not an outcome. No sign-in ends with it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>
    /// The address and the password are right and the address is verified. The result holds the id and the
    /// security stamp of the account, from which the caller makes the session.
    /// </summary>
    SignedIn = 1,

    /// <summary>The address or the password is empty; the result names each empty field.</summary>
    Invalid = 2,

    /// <summary>
    /// The address has no account, or the password is wrong. The two cases are one outcome on purpose.
    /// </summary>
    InvalidCredentials = 3,

    /// <summary>
    /// The password is right, and the address of the account is not verified yet. The outcome is given only
    /// after the right password, so it tells nothing to a caller who does not know the password.
    /// </summary>
    EmailNotVerified = 4,

    /// <summary>
    /// The account is locked after too many wrong passwords in a row. The password of the sign-in was not
    /// checked. The result holds the time the account stays locked.
    /// </summary>
    LockedOut = 5,
}
