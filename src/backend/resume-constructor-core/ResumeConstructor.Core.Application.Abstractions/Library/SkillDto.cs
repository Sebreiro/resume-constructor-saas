using System;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>A stored skill of a skill group.</summary>
public sealed class SkillDto
{
    /// <summary>Initializes a new instance of the <see cref="SkillDto"/> class.</summary>
    /// <param name="id">The id of the skill.</param>
    /// <param name="version">The version of the skill, which the next edit or deletion names.</param>
    /// <param name="createdAt">The moment the skill was made, which no edit changes.</param>
    /// <param name="name">The name.</param>
    public SkillDto(Guid id, int version, DateTimeOffset createdAt, string name)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Name = name;
    }

    /// <summary>Gets the id of the skill.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the skill, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the skill was made, which no edit changes.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the name.</summary>
    public string Name { get; private set; }
}
