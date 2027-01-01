namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>The values of a profile as a user typed them. Nothing in them is checked yet.</summary>
public sealed class ProfileValuesDto
{
    /// <summary>Initializes a new instance of the <see cref="ProfileValuesDto"/> class.</summary>
    /// <param name="fullName">The full name of the person, which is required.</param>
    /// <param name="location">The place where the person lives, which may be left out.</param>
    public ProfileValuesDto(string? fullName, string? location)
    {
        FullName = fullName;
        Location = location;
    }

    /// <summary>Gets the full name of the person, which is required.</summary>
    public string? FullName { get; private set; }

    /// <summary>Gets the place where the person lives, which may be left out.</summary>
    public string? Location { get; private set; }
}
