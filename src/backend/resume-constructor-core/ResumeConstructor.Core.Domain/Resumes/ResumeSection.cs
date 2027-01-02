using System;
using ResumeConstructor.Core.Domain.Ownership;

namespace ResumeConstructor.Core.Domain.Resumes;

/// <summary>
/// The place of one fixed section in one resume. An own section has no such row: it is an item of the library, and its
/// place stands in its <see cref="ResumeItem"/>. The places of both count in one sequence. A resume has at most one row
/// for a section, and only <see cref="UserResume"/> makes and changes it.
/// </summary>
public sealed class ResumeSection : IOwnedEntity
{
    /// <inheritdoc/>
    public Guid AccountId { get; private set; }

    /// <summary>Gets the id of the row.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the id of the resume the place belongs to.</summary>
    public Guid ResumeId { get; private set; }

    /// <summary>Gets the section.</summary>
    public FixedSection Section { get; private set; }

    /// <summary>
    /// Gets the place of the section, from 1 on, or nothing. A row without a place means the same as no row.
    /// </summary>
    public int? Position { get; private set; }

    /// <summary>Initializes a new instance of the <see cref="ResumeSection"/> class that has no place.</summary>
    /// <param name="id">The id of the row.</param>
    /// <param name="resume">The resume the place belongs to.</param>
    /// <param name="section">The section.</param>
    internal ResumeSection(Guid id, Resume resume, FixedSection section)
    {
        AccountId = resume.AccountId;
        Id = id;
        ResumeId = resume.Id;
        Section = section;
    }

    /// <summary>Puts the section at a place.</summary>
    /// <param name="position">The place, from 1 on.</param>
    /// <returns>True when the section had another place or none before.</returns>
    internal bool MoveTo(int position)
    {
        bool isMoved = Position != position;
        Position = position;
        return isMoved;
    }

    [Obsolete(message: "For EF Core only.")]
    private ResumeSection()
    {
    }
}
