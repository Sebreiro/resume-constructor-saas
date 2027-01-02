using System;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>PUT /api/library/profile</c>: every value of the profile, the library the form was opened for and
/// the version the user saw.
/// </summary>
public sealed class SaveProfileRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="SaveProfileRequestDto"/> class.</summary>
    /// <param name="libraryId">The id of the library, as the answer of <c>GET /api/library</c> names it.</param>
    /// <param name="fullName">
    /// The full name of the person. It is required: a body that leaves it out gets a field error, as one with a blank
    /// name does.
    /// </param>
    /// <param name="location">The place where the person lives. A body may leave it out.</param>
    /// <param name="version">
    /// The version of the profile the user saw. A body leaves it out when the user saw no profile.
    /// </param>
    public SaveProfileRequestDto(
            Guid libraryId,
            string? fullName = null,
            string? location = null,
            int? version = null)
    {
        LibraryId = libraryId;
        FullName = fullName;
        Location = location;
        Version = version;
    }

    /// <summary>
    /// Gets the id of the library the form was opened for. It is only compared with the library of the session and
    /// never decides whose profile is saved.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>Gets the full name of the person, which is required and holds at most 200 characters.</summary>
    public string? FullName { get; private set; }

    /// <summary>
    /// Gets the place where the person lives, which holds at most 200 characters; otherwise <see langword="null"/>.
    /// </summary>
    public string? Location { get; private set; }

    /// <summary>
    /// Gets the version of the profile the user saw; <see langword="null"/> when the user saw none. Nothing is saved
    /// when it is not the stored one.
    /// </summary>
    public int? Version { get; private set; }
}
