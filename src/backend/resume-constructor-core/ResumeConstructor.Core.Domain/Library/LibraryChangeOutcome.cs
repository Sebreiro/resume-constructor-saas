namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// What a change of a library came to. Everything but <see cref="Done"/> is a refusal that changed nothing.
/// </summary>
public enum LibraryChangeOutcome
{
    /// <summary>No outcome; it is never answered.</summary>
    Unknown = 0,

    /// <summary>The library is as the change asked for, also when it was so before.</summary>
    Done,

    /// <summary>
    /// The library has no item of the asked kind with the id. The id can be unknown, or belong to a deleted item,
    /// an item of another kind or an item of another list; no answer tells which.
    /// </summary>
    NotFound,

    /// <summary>The item or the profile has another version than the one the change was made for.</summary>
    VersionChanged,

    /// <summary>The new order leaves out an item that the list has.</summary>
    OrderChanged,

    /// <summary>The role is the only one of its job, and a job always has one.</summary>
    LastRole,

    /// <summary>The list has <see cref="LibraryLimits.MaxItemsInList"/> items.</summary>
    ListFull,

    /// <summary>The library has no room below <see cref="LibraryLimits.MaxItemsInLibrary"/> items.</summary>
    LibraryFull,
}
