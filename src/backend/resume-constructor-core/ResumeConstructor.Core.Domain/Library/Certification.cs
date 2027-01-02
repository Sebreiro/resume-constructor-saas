using System;
using ResumeConstructor.Core.Domain.Dates;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>A certificate the person holds. It has no parent.</summary>
public sealed class Certification : LibraryItem
{
    /// <summary>Gets the name of the certificate.</summary>
    public string Name { get; private set; }

    /// <summary>Gets the organisation that issued the certificate, or nothing.</summary>
    public string? Issuer { get; private set; }

    /// <summary>Gets the date the certificate was issued, or nothing when it is not known.</summary>
    public PartialDate? Issued { get; private set; }

    /// <summary>Gets the date the certificate expires, or nothing when none is known.</summary>
    public PartialDate? Expires { get; private set; }

    /// <summary>Gets the address of a web page that shows the certificate, or nothing.</summary>
    public string? Link { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="Certification"/> class.</summary>
    /// <param name="seed">The id and the time of creation.</param>
    /// <param name="accountId">The id of the account that owns the certification.</param>
    /// <param name="position">The place of the certification among the certifications.</param>
    /// <param name="values">The checked values.</param>
    internal Certification(ItemSeed seed, Guid accountId, int position, CertificationValues values)
            : base(
                    kind: LibraryItemKind.Certification,
                    seed: seed,
                    accountId: accountId,
                    parentId: null,
                    position: position)
    {
        Name = values.Name;
        Issuer = values.Issuer;
        Issued = values.Issued;
        Expires = values.Expires;
        Link = values.Link;
    }

    /// <summary>
    /// Gives the certification other values and raises its version. The values it has change nothing.
    /// </summary>
    /// <param name="values">The checked values.</param>
    /// <returns>True when a value changed.</returns>
    internal bool Edit(CertificationValues values)
    {
        if (string.Equals(a: Name, b: values.Name, comparisonType: StringComparison.Ordinal)
                && string.Equals(a: Issuer, b: values.Issuer, comparisonType: StringComparison.Ordinal)
                && Issued == values.Issued
                && Expires == values.Expires
                && string.Equals(a: Link, b: values.Link, comparisonType: StringComparison.Ordinal))
        {
            return false;
        }

        Name = values.Name;
        Issuer = values.Issuer;
        Issued = values.Issued;
        Expires = values.Expires;
        Link = values.Link;
        RaiseVersion();
        return true;
    }

    [Obsolete(message: "For EF Core only.")]
    private Certification()
    {
        Name = string.Empty;
    }
}
