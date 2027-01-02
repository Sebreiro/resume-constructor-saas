using System;
using System.Collections.Generic;
using System.Linq;
using ResumeConstructor.Core.Application.Abstractions.Resumes;
using ResumeConstructor.Core.DAL.Abstractions.Resumes;
using ResumeConstructor.Core.Domain.Resumes;
using FixedSection = ResumeConstructor.Core.Application.Abstractions.Resumes.FixedSection;
using StoredFixedSection = ResumeConstructor.Core.Domain.Resumes.FixedSection;

namespace ResumeConstructor.Core.Application.Resumes;

/// <summary>
/// Maps the resumes between the use cases and the domain. A row is answered as it is stored: nothing is left out,
/// sorted or worked out here.
/// </summary>
internal static class ResumeMapping
{
    /// <summary>Gives the answer for a stored resume.</summary>
    /// <param name="stored">The resume with its rows.</param>
    /// <returns>The resume with every row it has.</returns>
    internal static ResumeDto ResumeOf(StoredResume stored)
    {
        return new ResumeDto(
                id: stored.Resume.Id,
                name: stored.Resume.Name,
                version: stored.Resume.Version,
                createdAt: stored.Resume.CreatedAt,
                revision: stored.Revision,
                items:
                [
                    .. stored.Items.Select(selector: row =>
                            new ResumeItemDto(itemId: row.ItemId, isShown: row.IsShown, position: row.Position)),
                ],
                sections:
                [
                    .. stored.Sections.Select(selector: row =>
                            new ResumeSectionDto(section: SectionOf(section: row.Section), position: row.Position)),
                ]);
    }

    /// <summary>Gives the answer for the resumes of an account.</summary>
    /// <param name="libraryId">The id of the library they are made from.</param>
    /// <param name="resumes">The resumes, in the order of the store.</param>
    /// <returns>The list in the same order.</returns>
    internal static ResumeListDto ListOf(Guid libraryId, IReadOnlyList<Resume> resumes)
    {
        return new ResumeListDto(
                libraryId: libraryId,
                resumes:
                [
                    .. resumes.Select(selector: resume => new ResumeListItemDto(
                            id: resume.Id,
                            name: resume.Name,
                            version: resume.Version,
                            createdAt: resume.CreatedAt)),
                ]);
    }

    /// <summary>Gives a place of a request as the domain knows it.</summary>
    /// <param name="place">The place, or nothing when the request holds an entry that is none.</param>
    /// <returns>
    /// The place, or nothing when it names no section, two of them, or a fixed one that does not exist. The use case
    /// refuses nothing, so no other section is ever put in its place.
    /// </returns>
    internal static SectionPlace? PlaceOf(SectionPlaceDto? place)
    {
        return place switch
        {
            { Section: FixedSection section, ItemId: null } => StoredSectionOf(section: section) is { } stored
                    ? SectionPlace.OfFixed(section: stored)
                    : null,
            { Section: null, ItemId: Guid itemId } => SectionPlace.OfOwn(itemId: itemId),
            _ => null,
        };
    }

    private static StoredFixedSection? StoredSectionOf(FixedSection section)
    {
        return section switch
        {
            FixedSection.Summaries => StoredFixedSection.Summaries,
            FixedSection.WorkExperience => StoredFixedSection.WorkExperience,
            FixedSection.Education => StoredFixedSection.Education,
            FixedSection.Skills => StoredFixedSection.Skills,
            FixedSection.Languages => StoredFixedSection.Languages,
            FixedSection.Projects => StoredFixedSection.Projects,
            FixedSection.Certifications => StoredFixedSection.Certifications,
            FixedSection.Unknown => null,
            _ => null,
        };
    }

    private static FixedSection SectionOf(StoredFixedSection section)
    {
        return section switch
        {
            StoredFixedSection.Summaries => FixedSection.Summaries,
            StoredFixedSection.WorkExperience => FixedSection.WorkExperience,
            StoredFixedSection.Education => FixedSection.Education,
            StoredFixedSection.Skills => FixedSection.Skills,
            StoredFixedSection.Languages => FixedSection.Languages,
            StoredFixedSection.Projects => FixedSection.Projects,
            StoredFixedSection.Certifications => FixedSection.Certifications,
            StoredFixedSection.Unknown => throw new ArgumentOutOfRangeException(paramName: nameof(section)),
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(section)),
        };
    }
}
