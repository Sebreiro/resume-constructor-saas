namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// A field a user fills in, as a broken rule names it. The names are general: a field that several kinds of item have
/// is one value, and the caller knows which kind was checked. The numbers are not stored.
/// </summary>
public enum LibraryField
{
    /// <summary>The full name of a person.</summary>
    FullName,

    /// <summary>A place: where a person lives, works or studies.</summary>
    Location,

    /// <summary>The type of an address or a number under which a person is reached.</summary>
    ContactType,

    /// <summary>The address or the number under which a person is reached.</summary>
    ContactValue,

    /// <summary>A label, which tells one item from others like it.</summary>
    Label,

    /// <summary>The name of a company.</summary>
    Company,

    /// <summary>The description of a company, on one line.</summary>
    JobDescription,

    /// <summary>A title.</summary>
    Title,

    /// <summary>The date something started.</summary>
    Start,

    /// <summary>The date something ended.</summary>
    End,

    /// <summary>A formatted text.</summary>
    Text,

    /// <summary>The address of a link in a formatted text.</summary>
    TextLink,

    /// <summary>A name.</summary>
    Name,

    /// <summary>The address of a web page that belongs to an item.</summary>
    Link,

    /// <summary>How well a person knows something.</summary>
    Level,

    /// <summary>What a person studied or the degree they got.</summary>
    Qualification,

    /// <summary>The place of learning that gives a qualification.</summary>
    Institution,

    /// <summary>The organisation that issued a document.</summary>
    Issuer,

    /// <summary>The date a document was issued.</summary>
    Issued,

    /// <summary>The date a document expires.</summary>
    Expires,

    /// <summary>A second line under a title.</summary>
    Subtitle,
}
