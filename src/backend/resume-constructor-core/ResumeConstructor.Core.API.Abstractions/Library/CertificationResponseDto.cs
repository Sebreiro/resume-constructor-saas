using System;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>A stored certification.</summary>
public sealed class CertificationResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="CertificationResponseDto"/> class.</summary>
    /// <param name="id">The id of the certification.</param>
    /// <param name="version">The version of the certification.</param>
    /// <param name="createdAt">The moment the certification was made.</param>
    /// <param name="name">The name of the certification.</param>
    /// <param name="issuer">The issuer; <see langword="null"/> when there is none.</param>
    /// <param name="issued">
    /// The date of issue as <c>YYYY-MM</c> or <c>YYYY</c>; <see langword="null"/> when none is known.
    /// </param>
    /// <param name="expires">The date of expiry in the same form; <see langword="null"/> when none is known.</param>
    /// <param name="link">The address that shows the proof; <see langword="null"/> when there is none.</param>
    public CertificationResponseDto(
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

    /// <summary>Gets the id of the certification, which never changes.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the certification, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the certification was made. An edit never changes it.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the name of the certification.</summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the issuer; <see langword="null"/> when there is none, and the member is then left out of the answer.
    /// </summary>
    public string? Issuer { get; private set; }

    /// <summary>
    /// Gets the date of issue as <c>YYYY-MM</c> or <c>YYYY</c>; <see langword="null"/> when none is known, and the
    /// member is then left out of the answer. It is no moment and has no time zone. It may stand without a date of
    /// expiry.
    /// </summary>
    public string? Issued { get; private set; }

    /// <summary>
    /// Gets the date of expiry in the same form; <see langword="null"/> when none is known, and the member is then left
    /// out of the answer. It may stand alone.
    /// </summary>
    public string? Expires { get; private set; }

    /// <summary>
    /// Gets the address that shows the proof; <see langword="null"/> when there is none, and the member is then left
    /// out of the answer.
    /// </summary>
    public string? Link { get; private set; }
}
