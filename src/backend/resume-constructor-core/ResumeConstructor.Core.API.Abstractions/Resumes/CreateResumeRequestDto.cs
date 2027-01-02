using System;

namespace ResumeConstructor.Core.API.Abstractions.Resumes;

/// <summary>
/// The body of <c>POST /api/resumes</c>: the name of a new resume, and the library the form was opened for. The new
/// resume says nothing about any item yet.
/// </summary>
public sealed class CreateResumeRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="CreateResumeRequestDto"/> class.</summary>
    /// <param name="libraryId">The id of the library, as the answer of <c>GET /api/resumes</c> names it.</param>
    /// <param name="name">
    /// The name of the resume. It is required: a body that leaves it out gets a field error, as one with a blank name
    /// does.
    /// </param>
    public CreateResumeRequestDto(Guid libraryId, string? name = null)
    {
        LibraryId = libraryId;
        Name = name;
    }

    /// <summary>
    /// Gets the id of the library the form was opened for. It is only compared with the library of the session and
    /// never decides where the resume is stored.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>
    /// Gets the name of the resume, which is required and holds at most 200 characters. Another resume may have the
    /// same name.
    /// </summary>
    public string? Name { get; private set; }
}
