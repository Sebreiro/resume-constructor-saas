using System;
using ResumeConstructor.Core.Domain.Dates;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The checked values of a certification. They are made by <see cref="Check"/> only.</summary>
public sealed class CertificationValues : RootValues<Certification>
{
    /// <summary>Gets the name of the certificate.</summary>
    public string Name { get; }

    /// <summary>Gets the organisation that issued the certificate, or nothing.</summary>
    public string? Issuer { get; }

    /// <summary>Gets the date the certificate was issued, or nothing when it is not known.</summary>
    public PartialDate? Issued { get; }

    /// <summary>Gets the date the certificate expires, or nothing when none is known.</summary>
    public PartialDate? Expires { get; }

    /// <summary>Gets the address of a web page that shows the certificate, or nothing.</summary>
    public string? Link { get; }

    /// <summary>
    /// Puts the values of a certification into their stored form and checks them. Each date may be missing, and an
    /// expiry before the date of issue is refused.
    /// </summary>
    /// <param name="name">The name, which is required.</param>
    /// <param name="issuer">The issuer, which may be left out.</param>
    /// <param name="issued">The date of issue as <c>YYYY-MM</c> or <c>YYYY</c>, which may be left out.</param>
    /// <param name="expires">The expiry in the same form, which may be left out.</param>
    /// <param name="link">The address of a web page, which may be left out.</param>
    /// <returns>The values, or every rule they broke.</returns>
    public static Checked<CertificationValues> Check(
            string? name,
            string? issuer,
            string? issued,
            string? expires,
            string? link)
    {
        var reader = new ValueReader();
        string nameLine = reader.ReadRequired(
                field: LibraryField.Name,
                value: name,
                limit: LibraryLimits.MaxNameLength);
        string? issuerLine = reader.ReadOptional(
                field: LibraryField.Issuer,
                value: issuer,
                limit: LibraryLimits.MaxNameLength);
        (PartialDate? issuedDate, PartialDate? expiresDate) = reader.ReadDates(
                startField: LibraryField.Issued,
                start: issued,
                endField: LibraryField.Expires,
                end: expires);
        string? address = reader.ReadOptionalWebAddress(field: LibraryField.Link, value: link);
        return reader.Answer(values: new CertificationValues(
                name: nameLine,
                issuer: issuerLine,
                issued: issuedDate,
                expires: expiresDate,
                link: address));
    }

    /// <inheritdoc/>
    internal override Certification Make(ItemSeed seed, Guid accountId, int position)
    {
        return new Certification(seed: seed, accountId: accountId, position: position, values: this);
    }

    /// <inheritdoc/>
    internal override bool ApplyTo(Certification item)
    {
        return item.Edit(values: this);
    }

    private CertificationValues(string name, string? issuer, PartialDate? issued, PartialDate? expires, string? link)
    {
        Name = name;
        Issuer = issuer;
        Issued = issued;
        Expires = expires;
        Link = link;
    }
}
