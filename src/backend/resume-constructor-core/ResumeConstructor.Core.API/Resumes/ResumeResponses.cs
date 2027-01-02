using System;
using System.Linq;
using ResumeConstructor.Core.API.Abstractions.Resumes;
using ResumeConstructor.Core.Application.Abstractions.Resumes;
using FixedSection = ResumeConstructor.Core.API.Abstractions.Resumes.FixedSection;
using UseCaseSection = ResumeConstructor.Core.Application.Abstractions.Resumes.FixedSection;

namespace ResumeConstructor.Core.API.Resumes;

/// <summary>
/// Maps the resumes between the use cases and the published contract. Every row is answered as it is stored, and every
/// place of an order is handed on as it came: nothing is sorted, left out or worked out here. A value that is not there
/// stays nothing and is left out of the answer.
/// </summary>
internal static class ResumeResponses
{
    /// <summary>Maps the resumes of an account.</summary>
    /// <param name="list">The resumes, in their order.</param>
    /// <returns>The list of the contract in the same order.</returns>
    internal static ResumesResponseDto ListOf(ResumeListDto list)
    {
        return new ResumesResponseDto(
                libraryId: list.LibraryId,
                resumes:
                [
                    .. list.Resumes.Select(selector: resume => new ResumeListItemResponseDto(
                            id: resume.Id,
                            name: resume.Name,
                            version: resume.Version,
                            createdAt: resume.CreatedAt)),
                ]);
    }

    /// <summary>Maps one resume with every row it has.</summary>
    /// <param name="resume">The stored resume.</param>
    /// <returns>The resume of the contract.</returns>
    internal static ResumeResponseDto ResumeOf(ResumeDto resume)
    {
        return new ResumeResponseDto(
                id: resume.Id,
                name: resume.Name,
                version: resume.Version,
                createdAt: resume.CreatedAt,
                revision: resume.Revision,
                items:
                [
                    .. resume.Items.Select(selector: row => new ResumeItemResponseDto(
                            itemId: row.ItemId,
                            isShown: row.IsShown,
                            position: row.Position)),
                ],
                sections:
                [
                    .. resume.Sections.Select(selector: row => new ResumeSectionResponseDto(
                            section: SectionOf(section: row.Section),
                            position: row.Position)),
                ]);
    }

    /// <summary>
    /// Maps one place of an order of the sections. A missing place, one that names nothing and one that names two
    /// sections are handed on as they are, because the use case refuses them.
    /// </summary>
    /// <param name="place">The place of the contract; nothing when the list holds <see langword="null"/>.</param>
    /// <returns>The place for the use case, or nothing.</returns>
    internal static SectionPlaceDto? PlaceOf(SectionPlaceRequestDto? place)
    {
        return place is null
                ? null
                : new SectionPlaceDto(section: UseCaseSectionOf(section: place.Section), itemId: place.ItemId);
    }

    /// <summary>
    /// Gives the section of the use cases with the same name. A value without a name becomes the one that no use case
    /// accepts.
    /// </summary>
    private static UseCaseSection? UseCaseSectionOf(FixedSection? section)
    {
        return section switch
        {
            null => null,
            FixedSection.Summaries => UseCaseSection.Summaries,
            FixedSection.WorkExperience => UseCaseSection.WorkExperience,
            FixedSection.Education => UseCaseSection.Education,
            FixedSection.Skills => UseCaseSection.Skills,
            FixedSection.Languages => UseCaseSection.Languages,
            FixedSection.Projects => UseCaseSection.Projects,
            FixedSection.Certifications => UseCaseSection.Certifications,
            _ => UseCaseSection.Unknown,
        };
    }

    /// <summary>Gives the section of the contract with the same name.</summary>
    private static FixedSection SectionOf(UseCaseSection section)
    {
        return section switch
        {
            UseCaseSection.Summaries => FixedSection.Summaries,
            UseCaseSection.WorkExperience => FixedSection.WorkExperience,
            UseCaseSection.Education => FixedSection.Education,
            UseCaseSection.Skills => FixedSection.Skills,
            UseCaseSection.Languages => FixedSection.Languages,
            UseCaseSection.Projects => FixedSection.Projects,
            UseCaseSection.Certifications => FixedSection.Certifications,
            _ => throw new ArgumentOutOfRangeException(
                    paramName: nameof(section),
                    actualValue: section,
                    message: "No stored resume has a row for this section."),
        };
    }
}
