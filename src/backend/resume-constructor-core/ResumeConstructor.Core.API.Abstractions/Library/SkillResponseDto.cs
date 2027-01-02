using System;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>A stored skill of a skill group.</summary>
public sealed class SkillResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="SkillResponseDto"/> class.</summary>
    /// <param name="id">The id of the skill.</param>
    /// <param name="version">The version of the skill.</param>
    /// <param name="name">The name of the skill.</param>
    public SkillResponseDto(Guid id, int version, string name)
    {
        Id = id;
        Version = version;
        Name = name;
    }

    /// <summary>Gets the id of the skill, which never changes.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the skill, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the name of the skill.</summary>
    public string Name { get; private set; }
}
