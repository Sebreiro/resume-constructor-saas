using System;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>POST /api/library/jobs</c>: every value of a new job with its first role, and the library the form
/// was opened for.
/// </summary>
public sealed class AddJobRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="AddJobRequestDto"/> class.</summary>
    /// <param name="libraryId">The id of the library, as the answer of <c>GET /api/library</c> names it.</param>
    /// <param name="role">The first role. A job always has one, so a body without it is refused.</param>
    /// <param name="company">
    /// The name of the company. It is required: a body that leaves it out gets a field error, as one with a blank name
    /// does.
    /// </param>
    /// <param name="description">The description of the company in one line. A body may leave it out.</param>
    public AddJobRequestDto(
            Guid libraryId,
            RoleRequestDto role,
            string? company = null,
            string? description = null)
    {
        LibraryId = libraryId;
        Role = role;
        Company = company;
        Description = description;
    }

    /// <summary>
    /// Gets the id of the library the form was opened for. It is only compared with the library of the session and
    /// never decides where the job is stored.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>
    /// Gets the first role, which is stored together with the job. A field error names one of its members by the path
    /// from the body down, such as <c>role.title</c>.
    /// </summary>
    public RoleRequestDto Role { get; private set; }

    /// <summary>Gets the name of the company, which is required and holds at most 200 characters.</summary>
    public string? Company { get; private set; }

    /// <summary>
    /// Gets the description of the company in one line, which holds at most 300 characters; otherwise
    /// <see langword="null"/>.
    /// </summary>
    public string? Description { get; private set; }
}
