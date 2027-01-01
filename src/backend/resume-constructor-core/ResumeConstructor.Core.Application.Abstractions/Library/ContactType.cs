namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>What a contact is.</summary>
public enum ContactType
{
    /// <summary>No type. No stored contact has it, and a contact with it is refused.</summary>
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
