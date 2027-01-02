using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>A stored project.</summary>
public sealed class ProjectResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="ProjectResponseDto"/> class.</summary>
    /// <param name="id">The id of the project.</param>
    /// <param name="version">The version of the project.</param>
    /// <param name="createdAt">The moment the project was made.</param>
    /// <param name="name">The name of the project.</param>
    /// <param name="link">The address of the project; <see langword="null"/> when there is none.</param>
    /// <param name="start">
    /// The start as <c>YYYY-MM</c> or <c>YYYY</c>; <see langword="null"/> when none is known.
    /// </param>
    /// <param name="end">The end in the same form; <see langword="null"/> when none is known.</param>
    /// <param name="runs">
    /// The text in its stored form, at least one run; <see langword="null"/> when there is none.
    /// </param>
    public ProjectResponseDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            string name,
            string? link,
            string? start,
            string? end,
            IReadOnlyList<TextRunResponseDto>? runs)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Name = name;
        Link = link;
        Start = start;
        End = end;
        Runs = runs;
    }

    /// <summary>Gets the id of the project, which never changes.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the project, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the project was made. An edit never changes it.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the name of the project.</summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the address of the project; <see langword="null"/> when there is none, and the member is then left out of
    /// the answer.
    /// </summary>
    public string? Link { get; private set; }

    /// <summary>
    /// Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>; <see langword="null"/> when none is known, and the member is
    /// then left out of the answer. It is no moment and has no time zone. It may stand without an end and then means
    /// that the work still goes on.
    /// </summary>
    public string? Start { get; private set; }

    /// <summary>
    /// Gets the end in the same form; <see langword="null"/> when none is known, and the member is then left out of the
    /// answer. It may stand alone and then only says when it ended.
    /// </summary>
    public string? End { get; private set; }

    /// <summary>
    /// Gets the text in its stored form, at least one run; <see langword="null"/> when there is none, and the member is
    /// then left out of the answer. It is never an empty list.
    /// </summary>
    public IReadOnlyList<TextRunResponseDto>? Runs { get; private set; }
}
