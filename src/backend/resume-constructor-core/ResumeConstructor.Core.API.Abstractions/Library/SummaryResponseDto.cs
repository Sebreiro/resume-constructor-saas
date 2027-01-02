using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>A stored summary.</summary>
public sealed class SummaryResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="SummaryResponseDto"/> class.</summary>
    /// <param name="id">The id of the summary.</param>
    /// <param name="version">The version of the summary.</param>
    /// <param name="createdAt">The moment the summary was made.</param>
    /// <param name="label">The label; <see langword="null"/> when there is none.</param>
    /// <param name="runs">The text in its stored form, at least one run.</param>
    public SummaryResponseDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            string? label,
            IReadOnlyList<TextRunResponseDto> runs)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Label = label;
        Runs = runs;
    }

    /// <summary>Gets the id of the summary, which never changes.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the summary, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the summary was made. An edit never changes it.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Gets the label; <see langword="null"/> when there is none, and the member is then left out of the answer. It is
    /// for the user only, who tells several summaries apart by it: no resume prints it.
    /// </summary>
    public string? Label { get; private set; }

    /// <summary>Gets the text in its stored form, at least one run.</summary>
    public IReadOnlyList<TextRunResponseDto> Runs { get; private set; }
}
