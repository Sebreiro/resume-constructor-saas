using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>The values of an education entry as a user typed them. Nothing in them is checked yet.</summary>
public sealed class EducationValuesDto
{
    /// <summary>Initializes a new instance of the <see cref="EducationValuesDto"/> class.</summary>
    /// <param name="qualification">The qualification, which is required.</param>
    /// <param name="institution">The institution, which is required.</param>
    /// <param name="location">The place of the institution, which may be left out.</param>
    /// <param name="start">The start as <c>YYYY-MM</c> or <c>YYYY</c>, which may be left out.</param>
    /// <param name="end">The end in the same form, which may be left out.</param>
    /// <param name="runs">The runs of the text, which may be left out.</param>
    public EducationValuesDto(
            string? qualification,
            string? institution,
            string? location,
            string? start,
            string? end,
            IReadOnlyList<TextRunDto?>? runs)
    {
        Qualification = qualification;
        Institution = institution;
        Location = location;
        Start = start;
        End = end;
        Runs = runs;
    }

    /// <summary>Gets the qualification, which is required.</summary>
    public string? Qualification { get; private set; }

    /// <summary>Gets the institution, which is required.</summary>
    public string? Institution { get; private set; }

    /// <summary>Gets the place of the institution, which may be left out.</summary>
    public string? Location { get; private set; }

    /// <summary>Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>, which may be left out.</summary>
    public string? Start { get; private set; }

    /// <summary>Gets the end in the same form, which may be left out.</summary>
    public string? End { get; private set; }

    /// <summary>Gets the runs of the text, which may be left out.</summary>
    public IReadOnlyList<TextRunDto?>? Runs { get; private set; }
}
