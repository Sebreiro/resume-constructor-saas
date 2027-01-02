namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// How well a person knows a spoken language: a level of the Common European Framework of Reference, or a native
/// speaker.
/// </summary>
public enum LanguageLevel
{
    /// <summary>No level. No stored spoken language has it, and a spoken language with it is refused.</summary>
    Unknown = 0,

    /// <summary>The level A1, a beginner.</summary>
    A1 = 1,

    /// <summary>The level A2, elementary.</summary>
    A2 = 2,

    /// <summary>The level B1, intermediate.</summary>
    B1 = 3,

    /// <summary>The level B2, upper intermediate.</summary>
    B2 = 4,

    /// <summary>The level C1, advanced.</summary>
    C1 = 5,

    /// <summary>The level C2, proficient.</summary>
    C2 = 6,

    /// <summary>A native speaker.</summary>
    Native = 7,
}
