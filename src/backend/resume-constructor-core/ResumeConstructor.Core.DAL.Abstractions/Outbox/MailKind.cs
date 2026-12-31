namespace ResumeConstructor.Core.DAL.Abstractions.Outbox;

/// <summary>
/// The kind of an e-mail that the product queues for an account. The number of a value is what the database
/// stores, so values are only ever added, never renamed, renumbered or removed.
/// </summary>
public enum MailKind
{
    /// <summary>Not a valid value. It is never stored; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>The e-mail with the link that verifies the address of the account.</summary>
    VerifyEmail = 1,

    /// <summary>The e-mail with the link that sets a new password.</summary>
    ResetPassword = 2,

    /// <summary>The e-mail that tells the owner of an address that it already has an account.</summary>
    AccountExists = 3,
}
