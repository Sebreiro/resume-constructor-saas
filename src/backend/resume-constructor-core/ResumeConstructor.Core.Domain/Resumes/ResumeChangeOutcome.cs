namespace ResumeConstructor.Core.Domain.Resumes;

/// <summary>
/// What a change of a resume came to. Everything but <see cref="Done"/> is a refusal that changed nothing.
/// </summary>
public enum ResumeChangeOutcome
{
    /// <summary>No outcome; it is never answered.</summary>
    Unknown = 0,

    /// <summary>The resume is as the change asked for, also when it was so before.</summary>
    Done,

    /// <summary>
    /// There is no such resume, or the library has no item with an id the change names. The id can be unknown, or
    /// belong to a deleted item, an item of another account or an item of a kind the change is not about; no answer
    /// tells which.
    /// </summary>
    NotFound,

    /// <summary>The resume has another version than the one the change was made for.</summary>
    VersionChanged,

    /// <summary>The new order does not name one whole list, each entry once.</summary>
    OrderChanged,

    /// <summary>The account has <see cref="ResumeLimits.MaxResumes"/> resumes.</summary>
    ListFull,
}
