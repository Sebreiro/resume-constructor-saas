using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>GET /api/library</c>: everything the signed-in account keeps in its library, without what is
/// deleted. An account that saved nothing yet has no profile and two empty lists.
/// </summary>
public sealed class LibraryResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="LibraryResponseDto"/> class.</summary>
    /// <param name="libraryId">The id of the library.</param>
    /// <param name="profile">The profile; <see langword="null"/> while none was saved.</param>
    /// <param name="contacts">The contacts in their order.</param>
    /// <param name="jobs">The jobs in their order.</param>
    public LibraryResponseDto(
            Guid libraryId,
            ProfileResponseDto? profile,
            IReadOnlyList<ContactResponseDto> contacts,
            IReadOnlyList<JobResponseDto> jobs)
    {
        LibraryId = libraryId;
        Profile = profile;
        Contacts = contacts;
        Jobs = jobs;
    }

    /// <summary>
    /// Gets the id of the library. A request that names no stored item sends it back, so a form that was opened for
    /// one account can never save into the library of another one.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>
    /// Gets the profile; <see langword="null"/> while none was saved, and the member is then left out of the answer.
    /// </summary>
    public ProfileResponseDto? Profile { get; private set; }

    /// <summary>Gets the contacts in their order.</summary>
    public IReadOnlyList<ContactResponseDto> Contacts { get; private set; }

    /// <summary>Gets the jobs in their order.</summary>
    public IReadOnlyList<JobResponseDto> Jobs { get; private set; }
}
