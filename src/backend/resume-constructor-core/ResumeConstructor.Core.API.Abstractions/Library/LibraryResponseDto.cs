using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>GET /api/library</c>: everything the signed-in account keeps in its library, without what is
/// deleted. Each list is in the order its user gave it and is never missing: an account that saved nothing yet has no
/// profile, and every list is empty.
/// </summary>
public sealed class LibraryResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="LibraryResponseDto"/> class.</summary>
    /// <param name="libraryId">The id of the library.</param>
    /// <param name="profile">The profile; <see langword="null"/> while none was saved.</param>
    /// <param name="contacts">The contacts in their order.</param>
    /// <param name="jobs">The jobs in their order.</param>
    /// <param name="summaries">The summaries in their order.</param>
    /// <param name="education">The education entries in their order.</param>
    /// <param name="skillGroups">The skill groups in their order, each with its skills.</param>
    /// <param name="spokenLanguages">The spoken languages in their order.</param>
    /// <param name="projects">The projects in their order.</param>
    /// <param name="certifications">The certifications in their order.</param>
    /// <param name="customSections">The custom sections in their order, each with its items.</param>
    public LibraryResponseDto(
            Guid libraryId,
            ProfileResponseDto? profile,
            IReadOnlyList<ContactResponseDto> contacts,
            IReadOnlyList<JobResponseDto> jobs,
            IReadOnlyList<SummaryResponseDto> summaries,
            IReadOnlyList<EducationResponseDto> education,
            IReadOnlyList<SkillGroupResponseDto> skillGroups,
            IReadOnlyList<SpokenLanguageResponseDto> spokenLanguages,
            IReadOnlyList<ProjectResponseDto> projects,
            IReadOnlyList<CertificationResponseDto> certifications,
            IReadOnlyList<CustomSectionResponseDto> customSections)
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
    /// Gets the id of the library. A request that names no stored item sends it back, so a form that was opened for
    /// one account can never save into the library of another one.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>
    /// Gets the profile; <see langword="null"/> while none was saved, and the member is then left out of the answer.
    /// </summary>
    public ProfileResponseDto? Profile { get; private set; }

    /// <summary>Gets the contacts in their order.</summary>
    public IReadOnlyList<ContactResponseDto> Contacts { get; private set; }

    /// <summary>Gets the jobs in their order.</summary>
    public IReadOnlyList<JobResponseDto> Jobs { get; private set; }

    /// <summary>Gets the summaries in their order.</summary>
    public IReadOnlyList<SummaryResponseDto> Summaries { get; private set; }

    /// <summary>Gets the education entries in their order.</summary>
    public IReadOnlyList<EducationResponseDto> Education { get; private set; }

    /// <summary>Gets the skill groups in their order, each with its skills.</summary>
    public IReadOnlyList<SkillGroupResponseDto> SkillGroups { get; private set; }

    /// <summary>Gets the spoken languages in their order.</summary>
    public IReadOnlyList<SpokenLanguageResponseDto> SpokenLanguages { get; private set; }

    /// <summary>Gets the projects in their order.</summary>
    public IReadOnlyList<ProjectResponseDto> Projects { get; private set; }

    /// <summary>Gets the certifications in their order.</summary>
    public IReadOnlyList<CertificationResponseDto> Certifications { get; private set; }

    /// <summary>Gets the custom sections in their order, each with its items.</summary>
    public IReadOnlyList<CustomSectionResponseDto> CustomSections { get; private set; }
}
