namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>The values of a spoken language as a user typed them. Nothing in them is checked yet.</summary>
public sealed class SpokenLanguageValuesDto
{
    /// <summary>Initializes a new instance of the <see cref="SpokenLanguageValuesDto"/> class.</summary>
    /// <param name="name">The name of the language, which is required.</param>
    /// <param name="level">
    /// How well the person knows the language, or nothing when the level is missing, which is refused.
    /// </param>
    public SpokenLanguageValuesDto(string? name, LanguageLevel? level)
    {
        Name = name;
        Level = level;
    }

    /// <summary>Gets the name of the language, which is required.</summary>
    public string? Name { get; private set; }

    /// <summary>
    /// Gets how well the person knows the language, or nothing when the level is missing, which is refused.
    /// </summary>
    public LanguageLevel? Level { get; private set; }
}
