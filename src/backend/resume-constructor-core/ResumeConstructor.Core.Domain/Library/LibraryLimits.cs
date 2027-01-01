namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// The bounds of a library against misuse. They are technical bounds and no limits of a plan. The length of a link
/// address and the bounds of a formatted text are constants of their own types in <c>Text/</c>. A length is counted
/// in UTF-16 characters, on the value as it is stored.
/// </summary>
public static class LibraryLimits
{
    /// <summary>The greatest length of a name, a company, a title, a location and a label.</summary>
    public const int MaxNameLength = 200;

    /// <summary>The greatest length of the description of a job.</summary>
    public const int MaxDescriptionLength = 300;

    /// <summary>The greatest length of a phone number.</summary>
    public const int MaxPhoneLength = 50;

    /// <summary>The greatest number of items in one list; deleted ones are not counted.</summary>
    public const int MaxItemsInList = 200;

    /// <summary>The greatest number of items in one library, of every kind; deleted ones are not counted.</summary>
    public const int MaxItemsInLibrary = 2000;
}
