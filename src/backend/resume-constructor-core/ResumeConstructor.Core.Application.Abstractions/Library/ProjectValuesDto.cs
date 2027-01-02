using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>The values of a project as a user typed them. Nothing in them is checked yet.</summary>
public sealed class ProjectValuesDto
{
    /// <summary>Initializes a new instance of the <see cref="ProjectValuesDto"/> class.</summary>
    /// <param name="name">The name, which is required.</param>
    /// <param name="link">The address of a web page, which may be left out.</param>
    /// <param name="start">The start as <c>YYYY-MM</c> or <c>YYYY</c>, which may be left out.</param>
    /// <param name="end">The end in the same form, which may be left out.</param>
    /// <param name="runs">The runs of the text, which may be left out.</param>
    public ProjectValuesDto(string? name, string? link, string? start, string? end, IReadOnlyList<TextRunDto?>? runs)
    {
        Name = name;
        Link = link;
        Start = start;
        End = end;
        Runs = runs;
    }

    /// <summary>Gets the name, which is required.</summary>
    public string? Name { get; private set; }

    /// <summary>Gets the address of a web page, which may be left out.</summary>
    public string? Link { get; private set; }

    /// <summary>Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>, which may be left out.</summary>
    public string? Start { get; private set; }

    /// <summary>Gets the end in the same form, which may be left out.</summary>
    public string? End { get; private set; }

    /// <summary>Gets the runs of the text, which may be left out.</summary>
    public IReadOnlyList<TextRunDto?>? Runs { get; private set; }
}
