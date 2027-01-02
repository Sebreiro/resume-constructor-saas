namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>PUT /api/library/skill-groups/{skillGroupId}</c>: the name of the group, and the version the user
/// saw. Its skills are not part of it and stay as they are.
/// </summary>
public sealed class EditSkillGroupRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="EditSkillGroupRequestDto"/> class.</summary>
    /// <param name="version">The version of the group the user saw.</param>
    /// <param name="name">
    /// The name of the group. It is required: a body that leaves it out gets a field error, as one with a blank name
    /// does.
    /// </param>
    public EditSkillGroupRequestDto(int version, string? name = null)
    {
        Version = version;
        Name = name;
    }

    /// <summary>Gets the version of the group the user saw. Nothing is saved when it is not the stored one.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the name of the group, which is required and holds at most 200 characters.</summary>
    public string? Name { get; private set; }
}
