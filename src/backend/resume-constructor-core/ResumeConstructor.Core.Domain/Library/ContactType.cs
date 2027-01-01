namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// What a contact is. The numbers are stored: a number is only added, and never changed or used again.
/// </summary>
public enum ContactType
{
    /// <summary>No type; it is never stored.</summary>
    Unknown = 0,

    /// <summary>An e-mail address.</summary>
    Email = 1,

    /// <summary>A phone number.</summary>
    Phone = 2,

    /// <summary>The address of a page on LinkedIn.</summary>
    LinkedIn = 3,

    /// <summary>The address of a page on GitHub.</summary>
    GitHub = 4,

    /// <summary>The address of a website.</summary>
    Website = 5,

    /// <summary>The address of any other page, which a label names.</summary>
    Other = 6,
}
