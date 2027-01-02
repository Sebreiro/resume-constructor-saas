using System;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>A stored spoken language.</summary>
public sealed class SpokenLanguageDto
{
    /// <summary>Initializes a new instance of the <see cref="SpokenLanguageDto"/> class.</summary>
    /// <param name="id">The id of the spoken language.</param>
    /// <param name="version">The version of the spoken language, which the next edit or deletion names.</param>
    /// <param name="createdAt">The moment the spoken language was made, which no edit changes.</param>
    /// <param name="name">The name of the language, as it was typed.</param>
    /// <param name="level">How well the person knows the language.</param>
    public SpokenLanguageDto(Guid id, int version, DateTimeOffset createdAt, string name, LanguageLevel level)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Name = name;
        Level = level;
    }

    /// <summary>Gets the id of the spoken language.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the spoken language, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the spoken language was made, which no edit changes.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the name of the language, as it was typed.</summary>
    public string Name { get; private set; }

    /// <summary>Gets how well the person knows the language.</summary>
    public LanguageLevel Level { get; private set; }
}
