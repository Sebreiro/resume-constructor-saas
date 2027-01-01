namespace ResumeConstructor.Core.Domain.Library;

/// <summary>A field a user fills in, as a broken rule names it. The numbers are not stored.</summary>
public enum LibraryField
{
    /// <summary>The full name of the profile.</summary>
    FullName,

    /// <summary>The location of the profile.</summary>
    Location,

    /// <summary>The type of a contact.</summary>
    ContactType,

    /// <summary>The value of a contact: an address or a number.</summary>
    ContactValue,

    /// <summary>The label of a contact.</summary>
    ContactLabel,

    /// <summary>The company of a job.</summary>
    Company,

    /// <summary>The description of a job.</summary>
    JobDescription,

    /// <summary>The title of a role.</summary>
    RoleTitle,

    /// <summary>The start of a role.</summary>
    RoleStart,

    /// <summary>The end of a role.</summary>
    RoleEnd,

    /// <summary>The location of a role.</summary>
    RoleLocation,

    /// <summary>The text of a bullet.</summary>
    BulletText,

    /// <summary>The address of a link in the text of a bullet.</summary>
    BulletLink,
}
