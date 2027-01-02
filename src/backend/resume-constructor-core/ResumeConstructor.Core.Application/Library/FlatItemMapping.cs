using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>
/// Maps the kinds of items that stand directly in the library and have nothing under them to the DTOs of their use
/// cases.
/// </summary>
internal static class FlatItemMapping
{
    /// <summary>Gives a summary.</summary>
    /// <param name="summary">The summary.</param>
    /// <returns>The summary.</returns>
    internal static SummaryDto SummaryOf(Summary summary)
    {
        return new SummaryDto(
                id: summary.Id,
                version: summary.Version,
                createdAt: summary.CreatedAt,
                runs: TextRunMapping.RunsOf(text: summary.Text),
                label: summary.Label);
    }

    /// <summary>Gives an education entry.</summary>
    /// <param name="education">The education entry.</param>
    /// <returns>The education entry.</returns>
    internal static EducationDto EducationOf(Education education)
    {
        return new EducationDto(
                id: education.Id,
                version: education.Version,
                createdAt: education.CreatedAt,
                qualification: education.Qualification,
                institution: education.Institution,
                location: education.Location,
                start: education.Start?.ToString(),
                end: education.End?.ToString(),
                runs: education.Text is FormattedText text ? TextRunMapping.RunsOf(text: text) : null);
    }

    /// <summary>Gives a spoken language.</summary>
    /// <param name="spokenLanguage">The spoken language.</param>
    /// <returns>The spoken language.</returns>
    internal static SpokenLanguageDto SpokenLanguageOf(SpokenLanguage spokenLanguage)
    {
        return new SpokenLanguageDto(
                id: spokenLanguage.Id,
                version: spokenLanguage.Version,
                createdAt: spokenLanguage.CreatedAt,
                name: spokenLanguage.Name,
                level: LanguageLevelMapping.LevelOf(level: spokenLanguage.Level));
    }

    /// <summary>Gives a project.</summary>
    /// <param name="project">The project.</param>
    /// <returns>The project.</returns>
    internal static ProjectDto ProjectOf(Project project)
    {
        return new ProjectDto(
                id: project.Id,
                version: project.Version,
                createdAt: project.CreatedAt,
                name: project.Name,
                link: project.Link,
                start: project.Start?.ToString(),
                end: project.End?.ToString(),
                runs: project.Text is FormattedText text ? TextRunMapping.RunsOf(text: text) : null);
    }

    /// <summary>Gives a certification.</summary>
    /// <param name="certification">The certification.</param>
    /// <returns>The certification.</returns>
    internal static CertificationDto CertificationOf(Certification certification)
    {
        return new CertificationDto(
                id: certification.Id,
                version: certification.Version,
                createdAt: certification.CreatedAt,
                name: certification.Name,
                issuer: certification.Issuer,
                issued: certification.Issued?.ToString(),
                expires: certification.Expires?.ToString(),
                link: certification.Link);
    }
}
