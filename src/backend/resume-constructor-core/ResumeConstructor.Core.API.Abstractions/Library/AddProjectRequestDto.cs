using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>POST /api/library/projects</c>: every value of a new project, and the library the form was opened
/// for.
/// </summary>
public sealed class AddProjectRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="AddProjectRequestDto"/> class.</summary>
    /// <param name="libraryId">The id of the library, as the answer of <c>GET /api/library</c> names it.</param>
    /// <param name="name">
    /// The name of the project. It is required: a body that leaves it out gets a field error, as one with a blank name
    /// does.
    /// </param>
    /// <param name="link">The address of the project. A body may leave it out.</param>
    /// <param name="start">The start as <c>YYYY-MM</c> or <c>YYYY</c>. A body may leave it out.</param>
    /// <param name="end">The end in the same form. A body may leave it out.</param>
    /// <param name="runs">The text. A body may leave it out.</param>
    public AddProjectRequestDto(
            Guid libraryId,
            string? name = null,
            string? link = null,
            string? start = null,
            string? end = null,
            IReadOnlyList<TextRunRequestDto>? runs = null)
    {
        LibraryId = libraryId;
        Name = name;
        Link = link;
        Start = start;
        End = end;
        Runs = runs;
    }

    /// <summary>
    /// Gets the id of the library the form was opened for. It is only compared with the library of the session and
    /// never decides where the project is stored.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>Gets the name of the project, which is required and holds at most 200 characters.</summary>
    public string? Name { get; private set; }

    /// <summary>
    /// Gets the address of the project, a web address that starts with <c>https://</c> or <c>http://</c> and holds at
    /// most 1000 characters; otherwise <see langword="null"/>.
    /// </summary>
    public string? Link { get; private set; }

    /// <summary>
    /// Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>; <see langword="null"/> when none is known. It is no moment and
    /// has no time zone. It may stand without an end and then means that the work still goes on.
    /// </summary>
    public string? Start { get; private set; }

    /// <summary>
    /// Gets the end in the same form, which is not before the start; <see langword="null"/> when none is known. It may
    /// stand alone and then only says when it ended.
    /// </summary>
    public string? End { get; private set; }

    /// <summary>
    /// Gets the text, which is one paragraph; otherwise <see langword="null"/>. An empty text is no text. It holds at
    /// most 2000 characters and 80 runs, and at most 4000 characters together with its link addresses, counted on the
    /// stored form.
    /// </summary>
    public IReadOnlyList<TextRunRequestDto>? Runs { get; private set; }
}
