namespace ResumeConstructor.Core.Application.Abstractions.Resumes;

/// <summary>What a resume says about one fixed section: its place among all sections.</summary>
public sealed class ResumeSectionDto
{
    /// <summary>Initializes a new instance of the <see cref="ResumeSectionDto"/> class.</summary>
    /// <param name="section">The section.</param>
    /// <param name="position">The place of the section, or nothing when it has none of its own.</param>
    public ResumeSectionDto(FixedSection section, int? position)
    {
        Section = section;
        Position = position;
    }

    /// <summary>Gets the section.</summary>
    public FixedSection Section { get; private set; }

    /// <summary>
    /// Gets the place of the section among all sections of the resume, from 1 on and the ones the user made counted, or
    /// nothing when it has none of its own.
    /// </summary>
    public int? Position { get; private set; }
}
