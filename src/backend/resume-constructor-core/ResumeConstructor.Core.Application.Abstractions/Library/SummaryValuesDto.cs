using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>The values of a summary as a user typed them. Nothing in them is checked yet.</summary>
public sealed class SummaryValuesDto
{
    /// <summary>Initializes a new instance of the <see cref="SummaryValuesDto"/> class.</summary>
    /// <param name="runs">The runs of the text, which is required.</param>
    /// <param name="label">The label, by which its user tells it from the others; it may be left out.</param>
    public SummaryValuesDto(IReadOnlyList<TextRunDto?>? runs, string? label)
    {
        Runs = runs;
        Label = label;
    }

    /// <summary>Gets the runs of the text, which is required.</summary>
    public IReadOnlyList<TextRunDto?>? Runs { get; private set; }

    /// <summary>Gets the label, by which its user tells it from the others; it may be left out.</summary>
    public string? Label { get; private set; }
}
