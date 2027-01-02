using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>A stored custom item of a custom section.</summary>
public sealed class CustomItemResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="CustomItemResponseDto"/> class.</summary>
    /// <param name="id">The id of the custom item.</param>
    /// <param name="version">The version of the custom item.</param>
    /// <param name="createdAt">The moment the custom item was made.</param>
    /// <param name="title">The title.</param>
    /// <param name="subtitle">The subtitle; <see langword="null"/> when there is none.</param>
    /// <param name="start">
    /// The start as <c>YYYY-MM</c> or <c>YYYY</c>; <see langword="null"/> when none is known.
    /// </param>
    /// <param name="end">The end in the same form; <see langword="null"/> when none is known.</param>
    /// <param name="runs">
    /// The text in its stored form, at least one run; <see langword="null"/> when there is none.
    /// </param>
    public CustomItemResponseDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            string title,
            string? subtitle,
            string? start,
            string? end,
            IReadOnlyList<TextRunResponseDto>? runs)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Title = title;
        Subtitle = subtitle;
        Start = start;
        End = end;
        Runs = runs;
    }

    /// <summary>Gets the id of the custom item, which never changes.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the custom item, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the custom item was made. An edit never changes it.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the title.</summary>
    public string Title { get; private set; }

    /// <summary>
    /// Gets the subtitle; <see langword="null"/> when there is none, and the member is then left out of the answer. It
    /// names an organisation or a place, for example.
    /// </summary>
    public string? Subtitle { get; private set; }

    /// <summary>
    /// Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>; <see langword="null"/> when none is known, and the member is
    /// then left out of the answer. It is no moment and has no time zone. It may stand without an end and then means
    /// that it still goes on.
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
