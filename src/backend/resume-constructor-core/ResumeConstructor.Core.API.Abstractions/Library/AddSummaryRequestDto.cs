using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>POST /api/library/summaries</c>: every value of a new summary, and the library the form was opened
/// for.
/// </summary>
public sealed class AddSummaryRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="AddSummaryRequestDto"/> class.</summary>
    /// <param name="libraryId">The id of the library, as the answer of <c>GET /api/library</c> names it.</param>
    /// <param name="label">The label. A body may leave it out.</param>
    /// <param name="runs">
    /// The text. It is required: a body that leaves it out gets a field error, as one with an empty text does.
    /// </param>
    public AddSummaryRequestDto(Guid libraryId, string? label = null, IReadOnlyList<TextRunRequestDto>? runs = null)
    {
        LibraryId = libraryId;
        Label = label;
        Runs = runs;
    }

    /// <summary>
    /// Gets the id of the library the form was opened for. It is only compared with the library of the session and
    /// never decides where the summary is stored.
    /// </summary>
    public Guid LibraryId { get; private set; }

    /// <summary>
    /// Gets the label, which holds at most 200 characters; otherwise <see langword="null"/>. It is for the user only,
    /// who tells several summaries apart by it: no resume prints it.
    /// </summary>
    public string? Label { get; private set; }

    /// <summary>
    /// Gets the text, which is required and is one paragraph. It holds at most 2000 characters and 80 runs, and at most
    /// 4000 characters together with its link addresses, counted on the stored form.
    /// </summary>
    public IReadOnlyList<TextRunRequestDto>? Runs { get; private set; }
}
