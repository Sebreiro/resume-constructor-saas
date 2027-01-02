using System;
using ResumeConstructor.Core.Domain.Ownership;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// Who the person is. An account has one profile or none yet, and its owner is its key. It is no
/// <see cref="LibraryItem"/>, because every resume has it: it has no id, no position and no deletion. Only
/// <see cref="UserLibrary"/> makes and changes it.
/// </summary>
public sealed class Profile : IOwnedEntity
{
    /// <inheritdoc/>
    public Guid AccountId { get; private set; }

    /// <summary>Gets the full name of the person, as one text.</summary>
    public string FullName { get; private set; }

    /// <summary>Gets the place where the person lives, or nothing.</summary>
    public string? Location { get; private set; }

    /// <summary>
    /// Gets the version of the profile, from <see cref="LibraryItem.FirstVersion"/> on. It is raised by one when a
    /// field changes.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>
    /// Gets the language of the texts of the profile. It is always empty: the slot is kept for texts in more than
    /// one language.
    /// </summary>
    public string? Language { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="Profile"/> class.</summary>
    /// <param name="accountId">The id of the account that owns the profile.</param>
    /// <param name="values">The checked values.</param>
    internal Profile(Guid accountId, ProfileValues values)
    {
        AccountId = accountId;
        FullName = values.FullName;
        Location = values.Location;
        Version = LibraryItem.FirstVersion;
    }

    /// <summary>Gives the profile other values and raises its version. The values it has change nothing.</summary>
    /// <param name="values">The checked values.</param>
    /// <returns>True when a value changed.</returns>
    internal bool Edit(ProfileValues values)
    {
        if (string.Equals(a: FullName, b: values.FullName, comparisonType: StringComparison.Ordinal)
                && string.Equals(a: Location, b: values.Location, comparisonType: StringComparison.Ordinal))
        {
            return false;
        }

        FullName = values.FullName;
        Location = values.Location;
        Version++;
        return true;
    }

    [Obsolete(message: "For EF Core only.")]
    private Profile()
    {
        FullName = string.Empty;
    }
}
