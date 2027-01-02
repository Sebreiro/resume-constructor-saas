using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>PUT /api/library/custom-items/{customItemId}</c>: every value of the custom item, and the version the
/// user saw.
/// </summary>
public sealed class EditCustomItemRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="EditCustomItemRequestDto"/> class.</summary>
    /// <param name="version">The version of the custom item the user saw.</param>
    /// <param name="title">
    /// The title. It is required: a body that leaves it out gets a field error, as one with a blank title does.
    /// </param>
    /// <param name="subtitle">The subtitle. A body that leaves it out removes the stored one.</param>
    /// <param name="start">
    /// The start as <c>YYYY-MM</c> or <c>YYYY</c>. A body that leaves it out removes the stored one.
    /// </param>
    /// <param name="end">The end in the same form. A body that leaves it out removes the stored one.</param>
    /// <param name="runs">The text. A body that leaves it out removes the stored one.</param>
    public EditCustomItemRequestDto(
            int version,
            string? title = null,
            string? subtitle = null,
            string? start = null,
            string? end = null,
            IReadOnlyList<TextRunRequestDto>? runs = null)
    {
        Version = version;
        Title = title;
        Subtitle = subtitle;
        Start = start;
        End = end;
        Runs = runs;
    }

    /// <summary>
    /// Gets the version of the custom item the user saw. Nothing is saved when it is not the stored one.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>Gets the title, which is required and holds at most 200 characters.</summary>
    public string? Title { get; private set; }

    /// <summary>
    /// Gets the subtitle, which holds at most 200 characters; otherwise <see langword="null"/>. It names an
    /// organisation or a place, for example.
    /// </summary>
    public string? Subtitle { get; private set; }

    /// <summary>
    /// Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>; <see langword="null"/> when none is known. It is no moment and
    /// has no time zone. It may stand without an end and then means that it still goes on.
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
