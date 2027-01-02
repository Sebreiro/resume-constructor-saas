using System;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>POST /api/library/custom-sections</c>: the title of a new custom section, and the library the form
/// was opened for.
/// </summary>
public sealed class AddCustomSectionRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="AddCustomSectionRequestDto"/> class.</summary>
    /// <param name="libraryId">The id of the library, as the answer of <c>GET /api/library</c> names it.</param>
    /// <param name="title">
    /// The title of the section. It is required: a body that leaves it out gets a field error, as one with a blank
    /// title does.
    /// </param>
    public AddCustomSectionRequestDto(Guid libraryId, string? title = null)
    {
        LibraryId = libraryId;
        Title = title;
    }

    /// <summary>
    /// Gets the id of the library the form was opened for. It is only compared with the library of the session and
    /// never decides where the section is stored.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>Gets the title of the section, which is required and holds at most 200 characters.</summary>
    public string? Title { get; private set; }
}
