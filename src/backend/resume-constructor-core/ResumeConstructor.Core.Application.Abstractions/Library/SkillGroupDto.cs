using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>A stored skill group, with its skills.</summary>
public sealed class SkillGroupDto
{
    /// <summary>Initializes a new instance of the <see cref="SkillGroupDto"/> class.</summary>
    /// <param name="id">The id of the skill group.</param>
    /// <param name="version">The version of the skill group, which the next edit or deletion names.</param>
    /// <param name="createdAt">The moment the skill group was made, which no edit changes.</param>
    /// <param name="name">The name.</param>
    /// <param name="skills">The skills in their order, none for an empty skill group.</param>
    public SkillGroupDto(Guid id, int version, DateTimeOffset createdAt, string name, IReadOnlyList<SkillDto> skills)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Name = name;
        Skills = skills;
    }

    /// <summary>Gets the id of the skill group.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the skill group, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the skill group was made, which no edit changes.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the name.</summary>
    public string Name { get; private set; }

    /// <summary>Gets the skills in their order, none for an empty skill group.</summary>
    public IReadOnlyList<SkillDto> Skills { get; private set; }
}
