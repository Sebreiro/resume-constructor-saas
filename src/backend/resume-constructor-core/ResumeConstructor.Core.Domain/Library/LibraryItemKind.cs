namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// The kind of a library item. The numbers are stored: a number is only added, and never changed or used again.
/// </summary>
public enum LibraryItemKind
{
    /// <summary>A way to reach the person.</summary>
    Contact = 1,

    /// <summary>A company the person worked for.</summary>
    Job = 2,

    /// <summary>A position inside a job.</summary>
    Role = 3,

    /// <summary>A line of text under a role.</summary>
    Bullet = 4,

    /// <summary>A text that presents the person in a few lines.</summary>
    Summary = 5,

    /// <summary>A named group of skills.</summary>
    SkillGroup = 6,

    /// <summary>A skill inside a group.</summary>
    Skill = 7,

    /// <summary>An education the person finished or is in.</summary>
    Education = 8,

    /// <summary>A language the person speaks, with its level.</summary>
    SpokenLanguage = 9,

    /// <summary>A project of the person.</summary>
    Project = 10,

    /// <summary>A certificate the person holds.</summary>
    Certification = 11,

    /// <summary>A section with a title of the person's own.</summary>
    CustomSection = 12,

    /// <summary>An entry of a custom section.</summary>
    CustomItem = 13,
}
