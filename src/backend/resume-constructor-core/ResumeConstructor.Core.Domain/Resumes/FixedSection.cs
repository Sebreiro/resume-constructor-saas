namespace ResumeConstructor.Core.Domain.Resumes;

/// <summary>
/// A section that every resume has room for, beside the sections a user made. The numbers are stored: a number is only
/// added, and never changed or used again. The head of a resume, which is the name and the contacts, is no section,
/// because it always comes first.
/// </summary>
public enum FixedSection
{
    /// <summary>No section; it is never stored.</summary>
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
