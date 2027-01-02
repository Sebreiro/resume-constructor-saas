using System;
using LanguageLevel = ResumeConstructor.Core.Application.Abstractions.Library.LanguageLevel;
using StoredLanguageLevel = ResumeConstructor.Core.Domain.Library.LanguageLevel;

namespace ResumeConstructor.Core.Application.Library;

/// <summary>
/// Maps the level of a spoken language between the use cases and the domain, by its name in both directions.
/// </summary>
internal static class LanguageLevelMapping
{
    /// <summary>Gives a level as the domain knows it.</summary>
    /// <param name="level">The level a caller named, or nothing.</param>
    /// <returns>
    /// The level, or nothing for a missing one and for one that is none. The rules of a spoken language refuse
    /// nothing, so no other level is ever put in its place.
    /// </returns>
    internal static StoredLanguageLevel? StoredLevelOf(LanguageLevel? level)
    {
        return level switch
        {
            LanguageLevel.A1 => StoredLanguageLevel.A1,
            LanguageLevel.A2 => StoredLanguageLevel.A2,
            LanguageLevel.B1 => StoredLanguageLevel.B1,
            LanguageLevel.B2 => StoredLanguageLevel.B2,
            LanguageLevel.C1 => StoredLanguageLevel.C1,
            LanguageLevel.C2 => StoredLanguageLevel.C2,
            LanguageLevel.Native => StoredLanguageLevel.Native,
            LanguageLevel.Unknown => null,
            _ => null,
        };
    }

    /// <summary>Gives a stored level as the use cases answer it.</summary>
    /// <param name="level">The stored level.</param>
    /// <returns>The level of the same name.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The stored level has no name.</exception>
    internal static LanguageLevel LevelOf(StoredLanguageLevel level)
    {
        return level switch
        {
            StoredLanguageLevel.A1 => LanguageLevel.A1,
            StoredLanguageLevel.A2 => LanguageLevel.A2,
            StoredLanguageLevel.B1 => LanguageLevel.B1,
            StoredLanguageLevel.B2 => LanguageLevel.B2,
            StoredLanguageLevel.C1 => LanguageLevel.C1,
            StoredLanguageLevel.C2 => LanguageLevel.C2,
            StoredLanguageLevel.Native => LanguageLevel.Native,
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(level)),
        };
    }
}
