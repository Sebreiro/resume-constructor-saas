namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>
/// What a change belongs to. The numbers are stored: a number is only added, and never changed or used again.
/// </summary>
internal enum ChangeScope
{
    /// <summary>The library of the account; the id of the scope is the id of the account.</summary>
    Library = 1,

    /// <summary>One resume; the id of the scope is the id of the resume.</summary>
    Resume = 2,
}
