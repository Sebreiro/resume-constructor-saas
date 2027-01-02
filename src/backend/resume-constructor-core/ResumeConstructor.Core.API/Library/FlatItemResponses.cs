using ResumeConstructor.Core.API.Abstractions.Library;
using ResumeConstructor.Core.Application.Abstractions.Library;

namespace ResumeConstructor.Core.API.Library;

/// <summary>
/// Maps the sections of a library whose items have nothing under them from the use cases to the published contract.
/// A text that is not there stays nothing and is left out of the answer.
/// </summary>
internal static class FlatItemResponses
{
    /// <summary>Maps a summary.</summary>
    /// <param name="summary">The stored summary.</param>
    /// <returns>The summary of the contract.</returns>
    internal static SummaryResponseDto SummaryOf(SummaryDto summary)
    {
        return new SummaryResponseDto(
                id: summary.Id,
                version: summary.Version,
                createdAt: summary.CreatedAt,
                label: summary.Label,
                runs: LibraryResponses.AnswerRunsOf(runs: summary.Runs));
    }

    /// <summary>Maps an education entry.</summary>
    /// <param name="education">The stored education entry.</param>
    /// <returns>The education entry of the contract.</returns>
    internal static EducationResponseDto EducationOf(EducationDto education)
    {
        return new EducationResponseDto(
                id: education.Id,
                version: education.Version,
                createdAt: education.CreatedAt,
                qualification: education.Qualification,
                institution: education.Institution,
                location: education.Location,
                start: education.Start,
                end: education.End,
                runs: education.Runs is null ? null : LibraryResponses.AnswerRunsOf(runs: education.Runs));
    }

    /// <summary>Maps a spoken language.</summary>
    /// <param name="spokenLanguage">The stored spoken language.</param>
    /// <returns>The spoken language of the contract.</returns>
    internal static SpokenLanguageResponseDto SpokenLanguageOf(SpokenLanguageDto spokenLanguage)
    {
        return new SpokenLanguageResponseDto(
                id: spokenLanguage.Id,
                version: spokenLanguage.Version,
                createdAt: spokenLanguage.CreatedAt,
                name: spokenLanguage.Name,
                level: LanguageLevelNames.LevelOf(level: spokenLanguage.Level));
    }

    /// <summary>Maps a project.</summary>
    /// <param name="project">The stored project.</param>
    /// <returns>The project of the contract.</returns>
    internal static ProjectResponseDto ProjectOf(ProjectDto project)
    {
        return new ProjectResponseDto(
                id: project.Id,
                version: project.Version,
                createdAt: project.CreatedAt,
                name: project.Name,
                link: project.Link,
                start: project.Start,
                end: project.End,
                runs: project.Runs is null ? null : LibraryResponses.AnswerRunsOf(runs: project.Runs));
    }

    /// <summary>Maps a certification.</summary>
    /// <param name="certification">The stored certification.</param>
    /// <returns>The certification of the contract.</returns>
    internal static CertificationResponseDto CertificationOf(CertificationDto certification)
    {
        return new CertificationResponseDto(
                id: certification.Id,
                version: certification.Version,
                createdAt: certification.CreatedAt,
                name: certification.Name,
                issuer: certification.Issuer,
                issued: certification.Issued,
                expires: certification.Expires,
                link: certification.Link);
    }
}
