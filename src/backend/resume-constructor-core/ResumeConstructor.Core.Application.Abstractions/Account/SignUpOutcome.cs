namespace ResumeConstructor.Core.Application.Abstractions.Account;

/// <summary>How a sign-up ended.</summary>
public enum SignUpOutcome
{
    /// <summary>Not an outcome. No sign-up ends with it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>
    /// The sign-up was taken. The outcome is the same for an address that had no account and for one that already
    /// has an account, so it does not tell which of the two the address is.
    /// </summary>
    Accepted = 1,

    /// <summary>A value of the sign-up breaks a rule; the result names each field and its rule.</summary>
    Invalid = 2,

    /// <summary>
    /// The sign-up names a version of the terms of service or of the privacy policy that is not the current one.
    /// </summary>
    DocumentsChanged = 3,
}
