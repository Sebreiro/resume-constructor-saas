using System;
using LanguageLevel = ResumeConstructor.Core.API.Abstractions.Library.LanguageLevel;
using UseCaseLevel = ResumeConstructor.Core.Application.Abstractions.Library.LanguageLevel;

namespace ResumeConstructor.Core.API.Library;

/// <summary>
/// Maps the level of a spoken language between the published contract and the use cases, by its name in both
/// directions.
/// </summary>
internal static class LanguageLevelNames
{
    /// <summary>Gives the level that a request names.</summary>
    /// <param name="level">The level of the contract, or nothing for a body without one.</param>
    /// <returns>
    /// The level of the same name, or nothing for a missing one and for one that is none. The rules of a spoken
    /// language refuse nothing, so no other level is ever put in its place.
    /// </returns>
    internal static UseCaseLevel? UseCaseLevelOf(LanguageLevel? level)
    {
        return level switch
        {
            LanguageLevel.A1 => UseCaseLevel.A1,
            LanguageLevel.A2 => UseCaseLevel.A2,
            LanguageLevel.B1 => UseCaseLevel.B1,
            LanguageLevel.B2 => UseCaseLevel.B2,
            LanguageLevel.C1 => UseCaseLevel.C1,
            LanguageLevel.C2 => UseCaseLevel.C2,
            LanguageLevel.Native => UseCaseLevel.Native,
            LanguageLevel.Unknown => null,
            _ => null,
        };
    }

    /// <summary>Gives the level of a stored language as an answer names it.</summary>
    /// <param name="level">The level of the use cases.</param>
    /// <returns>The level of the same name.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The level has no name.</exception>
    internal static LanguageLevel LevelOf(UseCaseLevel level)
    {
        return level switch
        {
            UseCaseLevel.A1 => LanguageLevel.A1,
            UseCaseLevel.A2 => LanguageLevel.A2,
            UseCaseLevel.B1 => LanguageLevel.B1,
            UseCaseLevel.B2 => LanguageLevel.B2,
            UseCaseLevel.C1 => LanguageLevel.C1,
            UseCaseLevel.C2 => LanguageLevel.C2,
            UseCaseLevel.Native => LanguageLevel.Native,
            _ => throw new ArgumentOutOfRangeException(
                    paramName: nameof(level),
                    actualValue: level,
                    message: "No stored language has this level."),
        };
    }
}
