using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>A stored summary.</summary>
public sealed class SummaryDto
{
    /// <summary>Initializes a new instance of the <see cref="SummaryDto"/> class.</summary>
    /// <param name="id">The id of the summary.</param>
    /// <param name="version">The version of the summary, which the next edit or deletion names.</param>
    /// <param name="createdAt">The moment the summary was made, which no edit changes.</param>
    /// <param name="runs">The text in its stored form, at least one run.</param>
    /// <param name="label">The label, or nothing.</param>
    public SummaryDto(Guid id, int version, DateTimeOffset createdAt, IReadOnlyList<TextRunDto> runs, string? label)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Runs = runs;
        Label = label;
    }

    /// <summary>Gets the id of the summary.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the summary, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the summary was made, which no edit changes.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the text in its stored form, at least one run.</summary>
    public IReadOnlyList<TextRunDto> Runs { get; private set; }

    /// <summary>Gets the label, or nothing.</summary>
    public string? Label { get; private set; }
}
