namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>PUT /api/library/custom-sections/{customSectionId}</c>: the title of the section, and the version the
/// user saw. Its items are not part of it and stay as they are.
/// </summary>
public sealed class EditCustomSectionRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="EditCustomSectionRequestDto"/> class.</summary>
    /// <param name="version">The version of the section the user saw.</param>
    /// <param name="title">
    /// The title of the section. It is required: a body that leaves it out gets a field error, as one with a blank
    /// title does.
    /// </param>
    public EditCustomSectionRequestDto(int version, string? title = null)
    {
        Version = version;
        Title = title;
    }

    /// <summary>Gets the version of the section the user saw. Nothing is saved when it is not the stored one.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the title of the section, which is required and holds at most 200 characters.</summary>
    public string? Title { get; private set; }
}
