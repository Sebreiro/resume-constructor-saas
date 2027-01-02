using System.Linq;
using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;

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

    /// <summary>Gives a custom section with what stands under it.</summary>
    /// <param name="library">The library that holds the custom section.</param>
    /// <param name="customSection">The custom section.</param>
    /// <returns>The custom section with its items, none for an empty one.</returns>
    internal static CustomSectionDto CustomSectionOf(UserLibrary library, CustomSection customSection)
    {
        return new CustomSectionDto(
                id: customSection.Id,
                version: customSection.Version,
                createdAt: customSection.CreatedAt,
                title: customSection.Title,
                items: [.. library.ListOf<CustomItem>(parentId: customSection.Id).Select(selector: CustomItemOf)]);
    }

    /// <summary>Gives a custom item.</summary>
    /// <param name="customItem">The custom item.</param>
    /// <returns>The custom item.</returns>
    internal static CustomItemDto CustomItemOf(CustomItem customItem)
    {
        return new CustomItemDto(
                id: customItem.Id,
                version: customItem.Version,
                createdAt: customItem.CreatedAt,
                title: customItem.Title,
                subtitle: customItem.Subtitle,
                start: customItem.Start?.ToString(),
                end: customItem.End?.ToString(),
                runs: customItem.Text is FormattedText text ? TextRunMapping.RunsOf(text: text) : null);
    }
}
