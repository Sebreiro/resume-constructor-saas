namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>PUT /api/library/spoken-languages/{spokenLanguageId}</c>: every value of the spoken language, and the
/// version the user saw.
/// </summary>
public sealed class EditSpokenLanguageRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="EditSpokenLanguageRequestDto"/> class.</summary>
    /// <param name="version">The version of the spoken language the user saw.</param>
    /// <param name="name">
    /// The name of the language. It is required: a body that leaves it out gets a field error, as one with a blank name
    /// does.
    /// </param>
    /// <param name="level">The level. It is required: a body that leaves it out gets a field error.</param>
    public EditSpokenLanguageRequestDto(int version, string? name = null, LanguageLevel? level = null)
    {
        Version = version;
        Name = name;
        Level = level;
    }

    /// <summary>
    /// Gets the version of the spoken language the user saw. Nothing is saved when it is not the stored one.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>
    /// Gets the name of the language, which is required and holds at most 200 characters. It is free text and no
    /// language code.
    /// </summary>
    public string? Name { get; private set; }

    /// <summary>
    /// Gets the level, which is required; <see langword="null"/> when the body leaves it out. It is one of the seven
    /// steps of <see cref="LanguageLevel"/> and never a word of the user.
    /// </summary>
    public LanguageLevel? Level { get; private set; }
}
