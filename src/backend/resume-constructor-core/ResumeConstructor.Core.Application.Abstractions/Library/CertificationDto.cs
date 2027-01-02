using System;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>A stored certification.</summary>
public sealed class CertificationDto
{
    /// <summary>Initializes a new instance of the <see cref="CertificationDto"/> class.</summary>
    /// <param name="id">The id of the certification.</param>
    /// <param name="version">The version of the certification, which the next edit or deletion names.</param>
    /// <param name="createdAt">The moment the certification was made, which no edit changes.</param>
    /// <param name="name">The name.</param>
    /// <param name="issuer">Who issued it, or nothing.</param>
    /// <param name="issued">The date of issue as <c>YYYY-MM</c> or <c>YYYY</c>, or nothing.</param>
    /// <param name="expires">The date of expiry in the same form, or nothing.</param>
    /// <param name="link">The address of a web page, or nothing.</param>
    public CertificationDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            string name,
            string? issuer,
            string? issued,
            string? expires,
            string? link)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Name = name;
        Issuer = issuer;
        Issued = issued;
        Expires = expires;
        Link = link;
    }

    /// <summary>Gets the id of the certification.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the certification, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the certification was made, which no edit changes.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the name.</summary>
    public string Name { get; private set; }

    /// <summary>Gets who issued it, or nothing.</summary>
    public string? Issuer { get; private set; }

    /// <summary>Gets the date of issue as <c>YYYY-MM</c> or <c>YYYY</c>, or nothing.</summary>
    public string? Issued { get; private set; }

    /// <summary>Gets the date of expiry in the same form, or nothing.</summary>
    public string? Expires { get; private set; }

    /// <summary>Gets the address of a web page, or nothing.</summary>
    public string? Link { get; private set; }
}
