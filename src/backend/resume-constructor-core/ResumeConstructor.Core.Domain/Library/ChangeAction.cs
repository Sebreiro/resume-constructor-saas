namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// What a user did in one change, as the history of changes names it. The numbers are stored: a number is only
/// added, and never changed or used again. Each kind of item has ten numbers of its own, from ten times the number of
/// its <see cref="LibraryItemKind"/> on.
/// <para>
/// A resume has three kinds of rows with ten numbers each, in the same way: the resume itself is kind 101, what it
/// says about an item is kind 102, and the place of a fixed section is kind 103. These kinds are no
/// <see cref="LibraryItemKind"/>. An action has the number of the kind it is about, also when it changes rows of
/// another one, as an order of the sections does.
/// </para>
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

    /// <summary>A summary was added.</summary>
    SummaryAdded = 50,

    /// <summary>A summary was edited.</summary>
    SummaryEdited = 51,

    /// <summary>A summary was deleted.</summary>
    SummaryDeleted = 52,

    /// <summary>The summaries were put into another order.</summary>
    SummariesReordered = 53,

    /// <summary>A skill group was added.</summary>
    SkillGroupAdded = 60,

    /// <summary>A skill group was edited.</summary>
    SkillGroupEdited = 61,

    /// <summary>A skill group was deleted, with the skills under it.</summary>
    SkillGroupDeleted = 62,

    /// <summary>The skill groups were put into another order.</summary>
    SkillGroupsReordered = 63,

    /// <summary>A skill was added.</summary>
    SkillAdded = 70,

    /// <summary>A skill was edited.</summary>
    SkillEdited = 71,

    /// <summary>A skill was deleted.</summary>
    SkillDeleted = 72,

    /// <summary>The skills of a group were put into another order.</summary>
    SkillsReordered = 73,

    /// <summary>An education entry was added.</summary>
    EducationAdded = 80,

    /// <summary>An education entry was edited.</summary>
    EducationEdited = 81,

    /// <summary>An education entry was deleted.</summary>
    EducationDeleted = 82,

    /// <summary>The education entries were put into another order.</summary>
    EducationReordered = 83,

    /// <summary>A spoken language was added.</summary>
    SpokenLanguageAdded = 90,

    /// <summary>A spoken language was edited.</summary>
    SpokenLanguageEdited = 91,

    /// <summary>A spoken language was deleted.</summary>
    SpokenLanguageDeleted = 92,

    /// <summary>The spoken languages were put into another order.</summary>
    SpokenLanguagesReordered = 93,

    /// <summary>A project was added.</summary>
    ProjectAdded = 100,

    /// <summary>A project was edited.</summary>
    ProjectEdited = 101,

    /// <summary>A project was deleted.</summary>
    ProjectDeleted = 102,

    /// <summary>The projects were put into another order.</summary>
    ProjectsReordered = 103,

    /// <summary>A certification was added.</summary>
    CertificationAdded = 110,

    /// <summary>A certification was edited.</summary>
    CertificationEdited = 111,

    /// <summary>A certification was deleted.</summary>
    CertificationDeleted = 112,

    /// <summary>The certifications were put into another order.</summary>
    CertificationsReordered = 113,

    /// <summary>A custom section was added.</summary>
    CustomSectionAdded = 120,

    /// <summary>A custom section was edited.</summary>
    CustomSectionEdited = 121,

    /// <summary>A custom section was deleted, with the items under it.</summary>
    CustomSectionDeleted = 122,

    /// <summary>The custom sections were put into another order.</summary>
    CustomSectionsReordered = 123,

    /// <summary>A custom item was added.</summary>
    CustomItemAdded = 130,

    /// <summary>A custom item was edited.</summary>
    CustomItemEdited = 131,

    /// <summary>A custom item was deleted.</summary>
    CustomItemDeleted = 132,

    /// <summary>The items of a custom section were put into another order.</summary>
    CustomItemsReordered = 133,

    /// <summary>A resume was made.</summary>
    ResumeCreated = 1010,

    /// <summary>A resume got another name.</summary>
    ResumeRenamed = 1011,

    /// <summary>A resume was deleted.</summary>
    ResumeDeleted = 1012,

    /// <summary>Items were put into a resume.</summary>
    ResumeItemsTicked = 1020,

    /// <summary>Items were left out of a resume.</summary>
    ResumeItemsLeftOut = 1021,

    /// <summary>A list of items was put into another order for one resume.</summary>
    ResumeItemsOrdered = 1022,

    /// <summary>The sections of a resume were put into another order.</summary>
    ResumeSectionsOrdered = 1030,
}
