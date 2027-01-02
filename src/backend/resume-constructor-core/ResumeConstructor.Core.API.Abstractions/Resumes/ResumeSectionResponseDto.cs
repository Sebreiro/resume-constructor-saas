namespace ResumeConstructor.Core.API.Abstractions.Resumes;

/// <summary>
/// What a resume says about one fixed section: its place among all sections. A section the resume says nothing about
/// has no row. A custom section has no row here: its place is the position of its item row.
/// </summary>
public sealed class ResumeSectionResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="ResumeSectionResponseDto"/> class.</summary>
    /// <param name="section">The fixed section.</param>
    /// <param name="position">The place of the section; <see langword="null"/> when it has none of its own.</param>
    public ResumeSectionResponseDto(FixedSection section, int? position)
    {
        Section = section;
        Position = position;
    }

    /// <summary>Gets the fixed section. A resume has at most one row for a section.</summary>
    public FixedSection Section { get; private set; }

    /// <summary>
    /// Gets the place of the section among all sections of this resume, the custom ones included. It is
    /// <see langword="null"/> when the section has no place of its own, and the member is then left out of the answer.
    /// </summary>
    public int? Position { get; private set; }
}
