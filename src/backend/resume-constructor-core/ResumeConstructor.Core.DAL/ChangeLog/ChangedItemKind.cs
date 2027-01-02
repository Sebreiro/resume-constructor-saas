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

    /// <summary>A spoken language.</summary>
    SpokenLanguage = 9,

    /// <summary>The profile; the id of the item is the id of the account.</summary>
    Profile = 100,
}
