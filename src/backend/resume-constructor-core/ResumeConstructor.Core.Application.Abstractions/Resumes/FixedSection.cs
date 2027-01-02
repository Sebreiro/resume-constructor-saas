namespace ResumeConstructor.Core.Application.Abstractions.Resumes;

/// <summary>
/// A section that every resume has room for. A section the user made is no value here: it is an item of the library and
/// is named by its id. The HTTP layer maps it to an enum of its own, by name.
/// </summary>
public enum FixedSection
{
    /// <summary>No section. No answer has it, and a use case refuses it.</summary>
    Unknown = 0,

    /// <summary>The summaries.</summary>
    Summaries = 1,

    /// <summary>The jobs with their roles and bullets.</summary>
    WorkExperience = 2,

    /// <summary>The education entries.</summary>
    Education = 3,

    /// <summary>The skill groups with their skills.</summary>
    Skills = 4,

    /// <summary>The spoken languages.</summary>
    Languages = 5,

    /// <summary>The projects.</summary>
    Projects = 6,

    /// <summary>The certifications.</summary>
    Certifications = 7,
}
