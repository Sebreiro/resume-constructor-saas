using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>
/// The body of <c>PUT /api/library/projects/{projectId}</c>: every value of the project, and the version the user saw.
/// </summary>
public sealed class EditProjectRequestDto
{
    /// <summary>Initializes a new instance of the <see cref="EditProjectRequestDto"/> class.</summary>
    /// <param name="version">The version of the project the user saw.</param>
    /// <param name="name">
    /// The name of the project. It is required: a body that leaves it out gets a field error, as one with a blank name
    /// does.
    /// </param>
    /// <param name="link">The address of the project. A body that leaves it out removes the stored one.</param>
    /// <param name="start">
    /// The start as <c>YYYY-MM</c> or <c>YYYY</c>. A body that leaves it out removes the stored one.
    /// </param>
    /// <param name="end">The end in the same form. A body that leaves it out removes the stored one.</param>
    /// <param name="runs">The text. A body that leaves it out removes the stored one.</param>
    public EditProjectRequestDto(
            int version,
            string? name = null,
            string? link = null,
            string? start = null,
            string? end = null,
            IReadOnlyList<TextRunRequestDto>? runs = null)
    {
        Version = version;
        Name = name;
        Link = link;
        Start = start;
        End = end;
        Runs = runs;
    }

    /// <summary>Gets the version of the project the user saw. Nothing is saved when it is not the stored one.</summary>
    public int Version { get; private set; }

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
