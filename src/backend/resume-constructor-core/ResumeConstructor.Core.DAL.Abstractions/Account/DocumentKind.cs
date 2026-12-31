namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// The kind of a legal document that an account accepts. The number of a value is what the database stores, so
/// values are only ever added, never renamed, renumbered or removed.
/// </summary>
public enum DocumentKind
{
    /// <summary>Not a valid value. It is never stored; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>The terms of service.</summary>
    Terms = 1,

    /// <summary>The privacy policy.</summary>
    Privacy = 2,
}
