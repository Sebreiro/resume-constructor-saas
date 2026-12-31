namespace ResumeConstructor.Core.DAL.Abstractions.Account;

/// <summary>
/// One legal document that a new account accepts: the kind of the document and the version name the visitor saw.
/// The time of the acceptance is the time the account is made.
/// </summary>
public sealed class AccountConsentDto
{
    /// <summary>Initializes a new instance of the <see cref="AccountConsentDto"/> class.</summary>
    /// <param name="kind">The kind of the document.</param>
    /// <param name="version">The version name of the document that was accepted.</param>
    public AccountConsentDto(DocumentKind kind, string version)
    {
        Kind = kind;
        Version = version;
    }

    /// <summary>Gets the kind of the document.</summary>
    public DocumentKind Kind { get; private set; }

    /// <summary>Gets the version name of the document that was accepted.</summary>
    public string Version { get; private set; }
}
