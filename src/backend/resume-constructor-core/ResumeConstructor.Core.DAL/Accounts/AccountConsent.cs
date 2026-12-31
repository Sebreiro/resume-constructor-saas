using System;
using ResumeConstructor.Core.DAL.Abstractions.Account;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// The proof that an account accepted one version of one legal document, stored in the table
/// <c>account_consent</c>. An account has one row per document and version: accepting the same version again
/// keeps the one row.
/// </summary>
internal sealed class AccountConsent
{
    /// <summary>Initializes a new instance of the <see cref="AccountConsent"/> class.</summary>
    /// <param name="accountId">The id of the account that accepted the document.</param>
    /// <param name="kind">The kind of the document.</param>
    /// <param name="version">The version name of the document that was accepted.</param>
    /// <param name="acceptedAt">The moment the document was accepted.</param>
    public AccountConsent(Guid accountId, DocumentKind kind, string version, DateTimeOffset acceptedAt)
    {
        AccountId = accountId;
        Kind = kind;
        Version = version;
        AcceptedAt = acceptedAt;
    }

    /// <summary>Gets the id of the account that accepted the document.</summary>
    public Guid AccountId { get; private set; }

    /// <summary>Gets the kind of the document.</summary>
    public DocumentKind Kind { get; private set; }

    /// <summary>Gets the version name of the document that was accepted.</summary>
    public string Version { get; private set; }

    /// <summary>Gets the moment the document was accepted.</summary>
    public DateTimeOffset AcceptedAt { get; private set; }

    [Obsolete(message: "For EF Core only.")]
    private AccountConsent()
    {
        Version = string.Empty;
    }
}
