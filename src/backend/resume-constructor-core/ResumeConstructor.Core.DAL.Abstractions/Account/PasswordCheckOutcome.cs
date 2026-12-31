namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// What a check of an address and a password found. A check answers exactly one of the three valid values. No
/// value tells an address that has no account from a wrong password or from a locked account: all three are
/// <see cref="Rejected"/>.
/// </summary>
public enum PasswordCheckOutcome
{
    /// <summary>Not a valid value. No check answers it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>
    /// The address has an account, its address is verified, the account is not locked and the password is right.
    /// </summary>
    Accepted = 1,

    /// <summary>
    /// The address has no account, or the password is wrong, or the account is locked after too many wrong
    /// passwords in a row, whatever the password is. The three cases are one answer on purpose.
    /// </summary>
    Rejected = 2,

    /// <summary>
    /// The password is right, and the address of the account is not verified yet. This value is given only after
    /// the right password, so it tells nothing to a caller who does not know the password.
    /// </summary>
    NotVerified = 3,
}
