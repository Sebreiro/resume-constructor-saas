namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>PUT /api/library/skills/{skillId}</c>: the name of the skill, and the version the user saw.
/// </summary>
public sealed class EditSkillRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="EditSkillRequestDto"/> class.</summary>
    /// <param name="version">The version of the skill the user saw.</param>
    /// <param name="name">
    /// The name of the skill. It is required: a body that leaves it out gets a field error, as one with a blank name
    /// does.
    /// </param>
    public EditSkillRequestDto(int version, string? name = null)
    {
        Version = version;
        Name = name;
    }

    /// <summary>Gets the version of the skill the user saw. Nothing is saved when it is not the stored one.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the name of the skill, which is required and holds at most 200 characters.</summary>
    public string? Name { get; private set; }
}
