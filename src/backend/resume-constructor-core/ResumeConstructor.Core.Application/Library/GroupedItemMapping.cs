using System.Linq;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>
/// Maps the kinds of items that hold a list of their own and may be empty, with what stands in those lists, to the
/// DTOs of their use cases.
/// </summary>
internal static class GroupedItemMapping
{
    /// <summary>Gives a skill group with what stands under it.</summary>
    /// <param name="library">The library that holds the skill group.</param>
    /// <param name="skillGroup">The skill group.</param>
    /// <returns>The skill group with its skills, none for an empty one.</returns>
    internal static SkillGroupDto SkillGroupOf(UserLibrary library, SkillGroup skillGroup)
    {
        return new SkillGroupDto(
                id: skillGroup.Id,
                version: skillGroup.Version,
                createdAt: skillGroup.CreatedAt,
                name: skillGroup.Name,
                skills: [.. library.ListOf<Skill>(parentId: skillGroup.Id).Select(selector: SkillOf)]);
    }

    /// <summary>Gives a skill.</summary>
    /// <param name="skill">The skill.</param>
    /// <returns>The skill.</returns>
    internal static SkillDto SkillOf(Skill skill)
    {
        return new SkillDto(id: skill.Id, version: skill.Version, createdAt: skill.CreatedAt, name: skill.Name);
    }
}
