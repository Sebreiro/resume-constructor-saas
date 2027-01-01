using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>The whole library of one account, without the items that are deleted.</summary>
public sealed class LibraryDto
{
    /// <summary>Initializes a new instance of the <see cref="LibraryDto"/> class.</summary>
    /// <param name="libraryId">The id of the library, which is the id of its account.</param>
    /// <param name="profile">The profile, or nothing when none was saved yet.</param>
    /// <param name="contacts">The contacts in their order.</param>
    /// <param name="jobs">The jobs in their order.</param>
    public LibraryDto(
            Guid libraryId,
            ProfileDto? profile,
            IReadOnlyList<ContactDto> contacts,
            IReadOnlyList<JobDto> jobs)
    {
        LibraryId = libraryId;
        Profile = profile;
        Contacts = contacts;
        Jobs = jobs;
    }

    /// <summary>
    /// Gets the id of the library, which is the id of its account. A save that names no stored item names the
    /// library by it, so a form can never save into the library of another account.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>Gets the profile, or nothing when none was saved yet.</summary>
    public ProfileDto? Profile { get; private set; }

    /// <summary>Gets the contacts in their order.</summary>
    public IReadOnlyList<ContactDto> Contacts { get; private set; }

    /// <summary>Gets the jobs in their order.</summary>
    public IReadOnlyList<JobDto> Jobs { get; private set; }
}
