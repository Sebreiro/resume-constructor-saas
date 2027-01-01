namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// What a user did in one change, as the history of changes names it. The numbers are stored: a number is only
/// added, and never changed or used again. Each kind of item has ten numbers of its own.
/// </summary>
public enum ChangeAction
{
    /// <summary>The profile was saved, for the first time or again.</summary>
    ProfileSaved = 1,

    /// <summary>A contact was added.</summary>
    ContactAdded = 10,

    /// <summary>A contact was edited.</summary>
    ContactEdited = 11,

    /// <summary>A contact was deleted.</summary>
    ContactDeleted = 12,

    /// <summary>The contacts were put into another order.</summary>
    ContactsReordered = 13,

    /// <summary>A job was added with its first role.</summary>
    JobAdded = 20,

    /// <summary>A job was edited.</summary>
    JobEdited = 21,

    /// <summary>A job was deleted, with everything under it.</summary>
    JobDeleted = 22,

    /// <summary>The jobs were put into another order.</summary>
    JobsReordered = 23,

    /// <summary>A role was added.</summary>
    RoleAdded = 30,

    /// <summary>A role was edited.</summary>
    RoleEdited = 31,

    /// <summary>A role was deleted, with everything under it.</summary>
    RoleDeleted = 32,

    /// <summary>The roles of a job were put into another order.</summary>
    RolesReordered = 33,

    /// <summary>A bullet was added.</summary>
    BulletAdded = 40,

    /// <summary>A bullet was edited.</summary>
    BulletEdited = 41,

    /// <summary>A bullet was deleted.</summary>
    BulletDeleted = 42,

    /// <summary>The bullets of a role were put into another order.</summary>
    BulletsReordered = 43,
}
