namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The stored profile of an account: a part of the answer of <c>GET /api/library</c> and the body of the answer of
/// <c>PUT /api/library/profile</c>.
/// </summary>
public sealed class ProfileResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="ProfileResponseDto"/> class.</summary>
    /// <param name="version">The version of the profile.</param>
    /// <param name="fullName">The full name of the person, as one text.</param>
    /// <param name="location">The place where the person lives; <see langword="null"/> when there is none.</param>
    public ProfileResponseDto(int version, string fullName, string? location)
    {
        Version = version;
        FullName = fullName;
        Location = location;
    }

    /// <summary>Gets the version of the profile, which the next save names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the full name of the person, as one text.</summary>
    public string FullName { get; private set; }

    /// <summary>
    /// Gets the place where the person lives; <see langword="null"/> when there is none, and the member is then left
    /// out of the answer.
    /// </summary>
    public string? Location { get; private set; }
}
