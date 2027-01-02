using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>PUT /api/library/summaries/{summaryId}</c>: every value of the summary, and the version the user saw.
/// </summary>
public sealed class EditSummaryRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="EditSummaryRequestDto"/> class.</summary>
    /// <param name="version">The version of the summary the user saw.</param>
    /// <param name="label">The label. A body that leaves it out removes the stored one.</param>
    /// <param name="runs">
    /// The text. It is required: a body that leaves it out gets a field error, as one with an empty text does.
    /// </param>
    public EditSummaryRequestDto(int version, string? label = null, IReadOnlyList<TextRunRequestDto>? runs = null)
    {
        Version = version;
        Label = label;
        Runs = runs;
    }

    /// <summary>Gets the version of the summary the user saw. Nothing is saved when it is not the stored one.</summary>
    public int Version { get; private set; }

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
