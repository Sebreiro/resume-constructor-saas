using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Domain.Resumes;

/// <summary>
/// The bounds of the resumes of an account against misuse. They are technical bounds and no limits of a plan. The
/// bounds of a request are checked by the use case that reads it, before a resume is asked for the change.
/// </summary>
public static class ResumeLimits
{
    /// <summary>The greatest number of resumes of one account; deleted ones are not counted.</summary>
    public const int MaxResumes = 200;

    /// <summary>The greatest length of the name of a resume, counted on the value as it is stored.</summary>
    public const int MaxNameLength = LibraryLimits.MaxNameLength;

    /// <summary>The greatest number of items in one tick.</summary>
    public const int MaxItemsInTick = 500;

    /// <summary>The greatest number of items in one order, which is a whole list of the library.</summary>
    public const int MaxItemsInOrder = LibraryLimits.MaxItemsInList;

    /// <summary>
    /// The greatest number of sections in one order: the seven of <see cref="FixedSection"/> and a whole list of own
    /// ones, which has at most <see cref="LibraryLimits.MaxItemsInList"/>.
    /// </summary>
    public const int MaxSectionsInOrder = 207;
}
