namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>POST /api/library/skill-groups/{skillGroupId}/skills</c>: the name of a new skill. The skill group in
/// the address belongs to one account, so the body names no library.
/// </summary>
public sealed class AddSkillRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="AddSkillRequestDto"/> class.</summary>
    /// <param name="name">
    /// The name of the skill. It is required: a body that leaves it out gets a field error, as one with a blank name
    /// does.
    /// </param>
    public AddSkillRequestDto(string? name = null)
    {
        Name = name;
    }

    /// <summary>Gets the name of the skill, which is required and holds at most 200 characters.</summary>
    public string? Name { get; private set; }
}
