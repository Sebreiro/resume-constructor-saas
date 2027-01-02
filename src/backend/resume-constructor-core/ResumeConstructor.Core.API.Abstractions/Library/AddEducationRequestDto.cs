using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>POST /api/library/education</c>: every value of a new education entry, and the library the form was
/// opened for.
/// </summary>
public sealed class AddEducationRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="AddEducationRequestDto"/> class.</summary>
    /// <param name="libraryId">The id of the library, as the answer of <c>GET /api/library</c> names it.</param>
    /// <param name="qualification">
    /// The qualification. It is required: a body that leaves it out gets a field error, as one with a blank one does.
    /// </param>
    /// <param name="institution">
    /// The institution. It is required: a body that leaves it out gets a field error, as one with a blank one does.
    /// </param>
    /// <param name="location">The place of study. A body may leave it out.</param>
    /// <param name="start">The start as <c>YYYY-MM</c> or <c>YYYY</c>. A body may leave it out.</param>
    /// <param name="end">The end in the same form. A body may leave it out.</param>
    /// <param name="runs">The text. A body may leave it out.</param>
    public AddEducationRequestDto(
            Guid libraryId,
            string? qualification = null,
            string? institution = null,
            string? location = null,
            string? start = null,
            string? end = null,
            IReadOnlyList<TextRunRequestDto>? runs = null)
    {
        LibraryId = libraryId;
        Qualification = qualification;
        Institution = institution;
        Location = location;
        Start = start;
        End = end;
        Runs = runs;
    }

    /// <summary>
    /// Gets the id of the library the form was opened for. It is only compared with the library of the session and
    /// never decides where the education entry is stored.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>Gets the qualification, which is required and holds at most 200 characters.</summary>
    public string? Qualification { get; private set; }

    /// <summary>Gets the institution, which is required and holds at most 200 characters.</summary>
    public string? Institution { get; private set; }

    /// <summary>
    /// Gets the place of study, which holds at most 200 characters; otherwise <see langword="null"/>.
    /// </summary>
    public string? Location { get; private set; }

    /// <summary>
    /// Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>; <see langword="null"/> when none is known. It is no moment and
    /// has no time zone. It may stand without an end and then means that the person still studies there.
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
