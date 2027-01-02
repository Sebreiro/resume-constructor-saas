namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>PUT /api/library/certifications/{certificationId}</c>: every value of the certification, and the
/// version the user saw.
/// </summary>
public sealed class EditCertificationRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="EditCertificationRequestDto"/> class.</summary>
    /// <param name="version">The version of the certification the user saw.</param>
    /// <param name="name">
    /// The name of the certification. It is required: a body that leaves it out gets a field error, as one with a blank
    /// name does.
    /// </param>
    /// <param name="issuer">The issuer. A body that leaves it out removes the stored one.</param>
    /// <param name="issued">
    /// The date of issue as <c>YYYY-MM</c> or <c>YYYY</c>. A body that leaves it out removes the stored one.
    /// </param>
    /// <param name="expires">
    /// The date of expiry in the same form. A body that leaves it out removes the stored one.
    /// </param>
    /// <param name="link">The address that shows the proof. A body that leaves it out removes the stored one.</param>
    public EditCertificationRequestDto(
            int version,
            string? name = null,
            string? issuer = null,
            string? issued = null,
            string? expires = null,
            string? link = null)
    {
        Version = version;
        Name = name;
        Issuer = issuer;
        Issued = issued;
        Expires = expires;
        Link = link;
    }

    /// <summary>
    /// Gets the version of the certification the user saw. Nothing is saved when it is not the stored one.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>Gets the name of the certification, which is required and holds at most 200 characters.</summary>
    public string? Name { get; private set; }

    /// <summary>Gets the issuer, which holds at most 200 characters; otherwise <see langword="null"/>.</summary>
    public string? Issuer { get; private set; }

    /// <summary>
    /// Gets the date of issue as <c>YYYY-MM</c> or <c>YYYY</c>; <see langword="null"/> when none is known. It is no
    /// moment and has no time zone. It may stand without a date of expiry.
    /// </summary>
    public string? Issued { get; private set; }

    /// <summary>
    /// Gets the date of expiry in the same form, which is not before the date of issue; <see langword="null"/> when
    /// none is known. It may stand alone.
    /// </summary>
    public string? Expires { get; private set; }

    /// <summary>
    /// Gets the address that shows the proof, a web address that starts with <c>https://</c> or <c>http://</c> and
    /// holds at most 1000 characters; otherwise <see langword="null"/>.
    /// </summary>
    public string? Link { get; private set; }
}
