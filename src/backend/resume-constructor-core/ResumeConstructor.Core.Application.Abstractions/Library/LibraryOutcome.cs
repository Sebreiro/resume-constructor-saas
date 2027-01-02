namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>
/// How a use case of the library or of a resume ended. Everything but <see cref="Done"/> is a refusal that stored
/// nothing.
/// </summary>
public enum LibraryOutcome
{
    /// <summary>Not an outcome. No result has it; it only forces an explicit value.</summary>
    Unknown = 0,

    /// <summary>The library or the resume is as the caller asked for, also when it was so before.</summary>
    Done = 1,

    /// <summary>No account has the id the caller named, so its session has to end.</summary>
    AccountGone = 2,

    /// <summary>A value breaks a rule. The result lists every broken one, and nothing was looked up.</summary>
    Invalid = 3,

    /// <summary>
    /// The account has no such resume, its library has no such item or no such parent, or the named library is not the
    /// one of the account. An id that never existed, a deleted one and one of another account all end so.
    /// </summary>
    NotFound = 4,

    /// <summary>The item, the profile or the resume has another version than the one the user saw.</summary>
    ItemChanged = 5,

    /// <summary>The new order leaves out an item that the list has.</summary>
    OrderChanged = 6,

    /// <summary>The role is the only one of its job, and a job always has one.</summary>
    LastRole = 7,

    /// <summary>The list takes no more items.</summary>
    ListFull = 8,

    /// <summary>The library takes no more items.</summary>
    LibraryFull = 9,
}
