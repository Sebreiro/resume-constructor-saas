namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>
/// What an entry of the change log is about. The kinds of library items have the numbers of
/// <see cref="ResumeConstructor.Core.Domain.Library.LibraryItemKind"/>, and everything else has a number from 100 on.
/// The numbers are stored: a number is only added, and never changed or used again.
/// </summary>
internal enum ChangedItemKind
{
    /// <summary>A contact.</summary>
    Contact = 1,

    /// <summary>A job.</summary>
    Job = 2,

    /// <summary>A role.</summary>
    Role = 3,

    /// <summary>A bullet.</summary>
    Bullet = 4,

    /// <summary>A summary.</summary>
    Summary = 5,

    /// <summary>A skill group.</summary>
    SkillGroup = 6,

    /// <summary>A skill.</summary>
    Skill = 7,

    /// <summary>An education entry.</summary>
    Education = 8,

    /// <summary>A spoken language.</summary>
    SpokenLanguage = 9,

    /// <summary>A project.</summary>
    Project = 10,

    /// <summary>A certification.</summary>
    Certification = 11,

    /// <summary>A custom section.</summary>
    CustomSection = 12,

    /// <summary>An item of a custom section.</summary>
    CustomItem = 13,

    /// <summary>The profile; the id of the item is the id of the account.</summary>
    Profile = 100,
}
