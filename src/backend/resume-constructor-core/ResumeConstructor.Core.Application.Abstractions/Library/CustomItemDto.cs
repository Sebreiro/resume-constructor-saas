using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>A stored custom item of a custom section.</summary>
public sealed class CustomItemDto
{
    /// <summary>Initializes a new instance of the <see cref="CustomItemDto"/> class.</summary>
    /// <param name="id">The id of the custom item.</param>
    /// <param name="version">The version of the custom item, which the next edit or deletion names.</param>
    /// <param name="createdAt">The moment the custom item was made, which no edit changes.</param>
    /// <param name="title">The title.</param>
    /// <param name="subtitle">The second line under the title, such as an organisation or a place, or nothing.</param>
    /// <param name="start">The start as <c>YYYY-MM</c> or <c>YYYY</c>, or nothing.</param>
    /// <param name="end">The end in the same form, or nothing.</param>
    /// <param name="runs">The text in its stored form, or nothing.</param>
    public CustomItemDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            string title,
            string? subtitle,
            string? start,
            string? end,
            IReadOnlyList<TextRunDto>? runs)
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

    /// <summary>Gets the id of the custom item.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the custom item, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the custom item was made, which no edit changes.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the title.</summary>
    public string Title { get; private set; }

    /// <summary>Gets the second line under the title, such as an organisation or a place, or nothing.</summary>
    public string? Subtitle { get; private set; }

    /// <summary>Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>, or nothing.</summary>
    public string? Start { get; private set; }

    /// <summary>Gets the end in the same form, or nothing.</summary>
    public string? End { get; private set; }

    /// <summary>Gets the text in its stored form, or nothing.</summary>
    public IReadOnlyList<TextRunDto>? Runs { get; private set; }
}
