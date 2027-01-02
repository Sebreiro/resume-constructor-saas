using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// The whole library of one account, without the items that are deleted. Each list stands in the order the user gave
/// it, and a list without items is an empty one.
/// </summary>
public sealed class LibraryDto
{
    /// <summary>Initializes a new instance of the <see cref="LibraryDto"/> class.</summary>
    /// <param name="libraryId">The id of the library, which is the id of its account.</param>
    /// <param name="profile">The profile, or nothing when none was saved yet.</param>
    /// <param name="contacts">The contacts in their order.</param>
    /// <param name="jobs">The jobs in their order.</param>
    /// <param name="summaries">The summaries in their order.</param>
    /// <param name="education">The education entries in their order.</param>
    /// <param name="skillGroups">The skill groups in their order, each with its skills.</param>
    /// <param name="spokenLanguages">The spoken languages in their order.</param>
    /// <param name="projects">The projects in their order.</param>
    /// <param name="certifications">The certifications in their order.</param>
    /// <param name="customSections">The custom sections in their order, each with its items.</param>
    public LibraryDto(
            Guid libraryId,
            ProfileDto? profile,
            IReadOnlyList<ContactDto> contacts,
            IReadOnlyList<JobDto> jobs,
            IReadOnlyList<SummaryDto> summaries,
            IReadOnlyList<EducationDto> education,
            IReadOnlyList<SkillGroupDto> skillGroups,
            IReadOnlyList<SpokenLanguageDto> spokenLanguages,
            IReadOnlyList<ProjectDto> projects,
            IReadOnlyList<CertificationDto> certifications,
            IReadOnlyList<CustomSectionDto> customSections)
    {
        LibraryId = libraryId;
        Profile = profile;
        Contacts = contacts;
        Jobs = jobs;
        Summaries = summaries;
        Education = education;
        SkillGroups = skillGroups;
        SpokenLanguages = spokenLanguages;
        Projects = projects;
        Certifications = certifications;
        CustomSections = customSections;
    }

    /// <summary>
    /// Gets the id of the library, which is the id of its account. A save that names no stored item names the
    /// library by it, so a form can never save into the library of another account.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>Gets the profile, or nothing when none was saved yet.</summary>
    public ProfileDto? Profile { get; private set; }

    /// <summary>Gets the contacts in their order.</summary>
    public IReadOnlyList<ContactDto> Contacts { get; private set; }

    /// <summary>Gets the jobs in their order.</summary>
    public IReadOnlyList<JobDto> Jobs { get; private set; }

    /// <summary>Gets the summaries in their order.</summary>
    public IReadOnlyList<SummaryDto> Summaries { get; private set; }

    /// <summary>Gets the education entries in their order.</summary>
    public IReadOnlyList<EducationDto> Education { get; private set; }

    /// <summary>Gets the skill groups in their order, each with its skills.</summary>
    public IReadOnlyList<SkillGroupDto> SkillGroups { get; private set; }

    /// <summary>Gets the spoken languages in their order.</summary>
    public IReadOnlyList<SpokenLanguageDto> SpokenLanguages { get; private set; }

    /// <summary>Gets the projects in their order.</summary>
    public IReadOnlyList<ProjectDto> Projects { get; private set; }

    /// <summary>Gets the certifications in their order.</summary>
    public IReadOnlyList<CertificationDto> Certifications { get; private set; }

    /// <summary>Gets the custom sections in their order, each with its items.</summary>
    public IReadOnlyList<CustomSectionDto> CustomSections { get; private set; }
}
