using System.Linq;
using ResumeConstructor.Core.API.Abstractions.Library;
using ResumeConstructor.Core.Application.Abstractions.Library;

namespace ResumeConstructor.Core.API.Library;

/// <summary>
/// Maps the sections of a library that have items under them, the skill groups and the custom sections, from the use
/// cases to the published contract. Every list keeps its order, and an empty one stays an empty list.
/// </summary>
internal static class GroupedItemResponses
{
    /// <summary>Maps a skill group with its skills.</summary>
    /// <param name="skillGroup">The stored skill group.</param>
    /// <returns>The skill group of the contract.</returns>
    internal static SkillGroupResponseDto SkillGroupOf(SkillGroupDto skillGroup)
    {
        return new SkillGroupResponseDto(
                id: skillGroup.Id,
                version: skillGroup.Version,
                createdAt: skillGroup.CreatedAt,
                name: skillGroup.Name,
                skills: [.. skillGroup.Skills.Select(selector: SkillOf)]);
    }

    /// <summary>Maps a skill.</summary>
    /// <param name="skill">The stored skill.</param>
    /// <returns>The skill of the contract.</returns>
    internal static SkillResponseDto SkillOf(SkillDto skill)
    {
        return new SkillResponseDto(
                id: skill.Id,
                version: skill.Version,
                createdAt: skill.CreatedAt,
                name: skill.Name);
    }

    /// <summary>Maps a custom section with its items.</summary>
    /// <param name="customSection">The stored custom section.</param>
    /// <returns>The custom section of the contract.</returns>
    internal static CustomSectionResponseDto CustomSectionOf(CustomSectionDto customSection)
    {
        return new CustomSectionResponseDto(
                id: customSection.Id,
                version: customSection.Version,
                createdAt: customSection.CreatedAt,
                title: customSection.Title,
                items: [.. customSection.Items.Select(selector: CustomItemOf)]);
    }

    /// <summary>Maps an item of a custom section.</summary>
    /// <param name="customItem">The stored item.</param>
    /// <returns>The item of the contract.</returns>
    internal static CustomItemResponseDto CustomItemOf(CustomItemDto customItem)
    {
        return new CustomItemResponseDto(
                id: customItem.Id,
                version: customItem.Version,
                createdAt: customItem.CreatedAt,
                title: customItem.Title,
                subtitle: customItem.Subtitle,
                start: customItem.Start,
                end: customItem.End,
                runs: customItem.Runs is null ? null : LibraryResponses.AnswerRunsOf(runs: customItem.Runs));
    }
}
