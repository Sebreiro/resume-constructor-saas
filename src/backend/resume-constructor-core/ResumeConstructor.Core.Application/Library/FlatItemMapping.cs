using ResumeConstructor.Core.Application.Abstractions.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>
/// Maps the kinds of items that stand directly in the library and have nothing under them to the DTOs of their use
/// cases.
/// </summary>
internal static class FlatItemMapping
{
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
}
