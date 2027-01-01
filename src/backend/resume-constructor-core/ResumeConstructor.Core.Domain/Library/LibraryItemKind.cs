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
}
