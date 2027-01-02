using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>A stored skill group with its skills.</summary>
public sealed class SkillGroupResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="SkillGroupResponseDto"/> class.</summary>
    /// <param name="id">The id of the group.</param>
    /// <param name="version">The version of the group.</param>
    /// <param name="createdAt">The moment the group was made.</param>
    /// <param name="name">The name of the group.</param>
    /// <param name="skills">The skills in their order. The list may be empty.</param>
    public SkillGroupResponseDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            string name,
            IReadOnlyList<SkillResponseDto> skills)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Name = name;
        Skills = skills;
    }

    /// <summary>Gets the id of the group, which never changes.</summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// Gets the version of the group, which the next edit or deletion names. A change of a skill does not raise it.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the group was made. An edit never changes it.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the name of the group.</summary>
    public string Name { get; private set; }

    /// <summary>Gets the skills in their order. The list may be empty and is never missing.</summary>
    public IReadOnlyList<SkillResponseDto> Skills { get; private set; }
}
