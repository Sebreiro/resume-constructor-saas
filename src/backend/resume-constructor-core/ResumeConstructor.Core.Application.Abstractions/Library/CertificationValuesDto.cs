namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>The values of a certification as a user typed them. Nothing in them is checked yet.</summary>
public sealed class CertificationValuesDto
{
    /// <summary>Initializes a new instance of the <see cref="CertificationValuesDto"/> class.</summary>
    /// <param name="name">The name, which is required.</param>
    /// <param name="issuer">Who issued it, which may be left out.</param>
    /// <param name="issued">The date of issue as <c>YYYY-MM</c> or <c>YYYY</c>, which may be left out.</param>
    /// <param name="expires">The date of expiry in the same form, which may be left out.</param>
    /// <param name="link">The address of a web page, which may be left out.</param>
    public CertificationValuesDto(string? name, string? issuer, string? issued, string? expires, string? link)
    {
        Name = name;
        Issuer = issuer;
        Issued = issued;
        Expires = expires;
        Link = link;
    }

    /// <summary>Gets the name, which is required.</summary>
    public string? Name { get; private set; }

    /// <summary>Gets who issued it, which may be left out.</summary>
    public string? Issuer { get; private set; }

    /// <summary>Gets the date of issue as <c>YYYY-MM</c> or <c>YYYY</c>, which may be left out.</summary>
    public string? Issued { get; private set; }

    /// <summary>Gets the date of expiry in the same form, which may be left out.</summary>
    public string? Expires { get; private set; }

    /// <summary>Gets the address of a web page, which may be left out.</summary>
    public string? Link { get; private set; }
}
