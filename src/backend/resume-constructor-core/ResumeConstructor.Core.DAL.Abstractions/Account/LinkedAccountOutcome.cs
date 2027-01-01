namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// What the making of an account that is linked to an account at an identity provider gave. Only
/// <see cref="Created"/> stored something; every other answer left the database as it was.
/// </summary>
public enum LinkedAccountOutcome
{
    /// <summary>Not a valid value. No call answers it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>
    /// The account is stored with its consents and its link. An account that held the address without a verified
    /// address is deleted.
    /// </summary>
    Created = 1,

    /// <summary>An account whose address is verified holds the address, so no account was made.</summary>
    AddressTaken = 2,

    /// <summary>Another account holds the link to this account at the provider, so no account was made.</summary>
    KeyInUse = 3,
}
