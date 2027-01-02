using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>The values of a custom item as a user typed them. Nothing in them is checked yet.</summary>
public sealed class CustomItemValuesDto
{
    /// <summary>Initializes a new instance of the <see cref="CustomItemValuesDto"/> class.</summary>
    /// <param name="title">The title, which is required.</param>
    /// <param name="subtitle">
    /// The second line under the title, such as an organisation or a place, which may be left out.
    /// </param>
    /// <param name="start">The start as <c>YYYY-MM</c> or <c>YYYY</c>, which may be left out.</param>
    /// <param name="end">The end in the same form, which may be left out.</param>
    /// <param name="runs">The runs of the text, which may be left out.</param>
    public CustomItemValuesDto(
            string? title,
            string? subtitle,
            string? start,
            string? end,
            IReadOnlyList<TextRunDto?>? runs)
    {
        Title = title;
        Subtitle = subtitle;
        Start = start;
        End = end;
        Runs = runs;
    }

    /// <summary>Gets the title, which is required.</summary>
    public string? Title { get; private set; }

    /// <summary>
    /// Gets the second line under the title, such as an organisation or a place, which may be left out.
    /// </summary>
    public string? Subtitle { get; private set; }

    /// <summary>Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>, which may be left out.</summary>
    public string? Start { get; private set; }

    /// <summary>Gets the end in the same form, which may be left out.</summary>
    public string? End { get; private set; }

    /// <summary>Gets the runs of the text, which may be left out.</summary>
    public IReadOnlyList<TextRunDto?>? Runs { get; private set; }
}
