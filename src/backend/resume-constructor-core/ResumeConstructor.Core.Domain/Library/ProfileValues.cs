namespace ResumeConstructor.Core.Domain.Library;

/// <summary>The checked values of a profile. They are made by <see cref="Check"/> only.</summary>
public sealed class ProfileValues
{
    /// <summary>Gets the full name of the person, as one text.</summary>
    public string FullName { get; }

    /// <summary>Gets the place where the person lives, or nothing.</summary>
    public string? Location { get; }

    /// <summary>Puts the values of a profile into their stored form and checks them.</summary>
    /// <param name="fullName">The full name, which is required.</param>
    /// <param name="location">The location, which may be left out.</param>
    /// <returns>The values, or every rule they broke.</returns>
    public static Checked<ProfileValues> Check(string? fullName, string? location)
    {
        var reader = new ValueReader();
        var values = new ProfileValues(
                fullName: reader.ReadRequired(
                        field: LibraryField.FullName,
                        value: fullName,
                        limit: LibraryLimits.MaxNameLength),
                location: reader.ReadOptional(
                        field: LibraryField.Location,
                        value: location,
                        limit: LibraryLimits.MaxNameLength));
        return reader.Answer(values: values);
    }

    private ProfileValues(string fullName, string? location)
    {
        FullName = fullName;
        Location = location;
    }
}
