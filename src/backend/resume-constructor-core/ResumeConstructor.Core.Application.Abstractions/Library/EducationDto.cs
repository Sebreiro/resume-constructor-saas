using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Library;

/// <summary>A stored education entry.</summary>
public sealed class EducationDto
{
    /// <summary>Initializes a new instance of the <see cref="EducationDto"/> class.</summary>
    /// <param name="id">The id of the education entry.</param>
    /// <param name="version">The version of the education entry, which the next edit or deletion names.</param>
    /// <param name="createdAt">The moment the education entry was made, which no edit changes.</param>
    /// <param name="qualification">The qualification.</param>
    /// <param name="institution">The institution.</param>
    /// <param name="location">The place of the institution, or nothing.</param>
    /// <param name="start">The start as <c>YYYY-MM</c> or <c>YYYY</c>, or nothing.</param>
    /// <param name="end">The end in the same form, or nothing.</param>
    /// <param name="runs">The text in its stored form, or nothing.</param>
    public EducationDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            string qualification,
            string institution,
            string? location,
            string? start,
            string? end,
            IReadOnlyList<TextRunDto>? runs)
    {
        Id = id;
        Version = version;
        CreatedAt = createdAt;
        Qualification = qualification;
        Institution = institution;
        Location = location;
        Start = start;
        End = end;
        Runs = runs;
    }

    /// <summary>Gets the id of the education entry.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the education entry, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the education entry was made, which no edit changes.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the qualification.</summary>
    public string Qualification { get; private set; }

    /// <summary>Gets the institution.</summary>
    public string Institution { get; private set; }

    /// <summary>Gets the place of the institution, or nothing.</summary>
    public string? Location { get; private set; }

    /// <summary>Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>, or nothing.</summary>
    public string? Start { get; private set; }

    /// <summary>Gets the end in the same form, or nothing.</summary>
    public string? End { get; private set; }

    /// <summary>Gets the text in its stored form, or nothing.</summary>
    public IReadOnlyList<TextRunDto>? Runs { get; private set; }
}
