using System;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>A stored spoken language.</summary>
public sealed class SpokenLanguageResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="SpokenLanguageResponseDto"/> class.</summary>
    /// <param name="id">The id of the spoken language.</param>
    /// <param name="version">The version of the spoken language.</param>
    /// <param name="createdAt">The moment the spoken language was made.</param>
    /// <param name="name">The name of the language.</param>
    /// <param name="level">The level.</param>
    public SpokenLanguageResponseDto(Guid id, int version, DateTimeOffset createdAt, string name, LanguageLevel level)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Name = name;
        Level = level;
    }

    /// <summary>Gets the id of the spoken language, which never changes.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the spoken language, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the spoken language was made. An edit never changes it.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the name of the language. It is free text and no language code.</summary>
    public string Name { get; private set; }

    /// <summary>Gets the level.</summary>
    public LanguageLevel Level { get; private set; }
}
