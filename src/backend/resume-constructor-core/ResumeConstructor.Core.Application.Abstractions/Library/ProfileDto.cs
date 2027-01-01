namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>The stored profile of an account.</summary>
public sealed class ProfileDto
{
    /// <summary>Initializes a new instance of the <see cref="ProfileDto"/> class.</summary>
    /// <param name="fullName">The full name of the person, as one text.</param>
    /// <param name="location">The place where the person lives, or nothing.</param>
    /// <param name="version">The version of the profile, which the next save names.</param>
    public ProfileDto(string fullName, string? location, int version)
    {
        FullName = fullName;
        Location = location;
        Version = version;
    }

    /// <summary>Gets the full name of the person, as one text.</summary>
    public string FullName { get; private set; }

    /// <summary>Gets the place where the person lives, or nothing.</summary>
    public string? Location { get; private set; }

    /// <summary>Gets the version of the profile, which the next save names.</summary>
    public int Version { get; private set; }
}
