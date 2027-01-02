using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Library;

/// <summary>A stored education entry.</summary>
public sealed class EducationResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="EducationResponseDto"/> class.</summary>
    /// <param name="id">The id of the education entry.</param>
    /// <param name="version">The version of the education entry.</param>
    /// <param name="createdAt">The moment the education entry was made.</param>
    /// <param name="qualification">The qualification.</param>
    /// <param name="institution">The institution.</param>
    /// <param name="location">The place of study; <see langword="null"/> when there is none.</param>
    /// <param name="start">
    /// The start as <c>YYYY-MM</c> or <c>YYYY</c>; <see langword="null"/> when none is known.
    /// </param>
    /// <param name="end">The end in the same form; <see langword="null"/> when none is known.</param>
    /// <param name="runs">
    /// The text in its stored form, at least one run; <see langword="null"/> when there is none.
    /// </param>
    public EducationResponseDto(
            Guid id,
            int version,
            DateTimeOffset createdAt,
            string qualification,
            string institution,
            string? location,
            string? start,
            string? end,
            IReadOnlyList<TextRunResponseDto>? runs)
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

    /// <summary>Gets the id of the education entry, which never changes.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the version of the education entry, which the next edit or deletion names.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the education entry was made. An edit never changes it.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the qualification.</summary>
    public string Qualification { get; private set; }

    /// <summary>Gets the institution.</summary>
    public string Institution { get; private set; }

    /// <summary>
    /// Gets the place of study; <see langword="null"/> when there is none, and the member is then left out of the
    /// answer.
    /// </summary>
    public string? Location { get; private set; }

    /// <summary>
    /// Gets the start as <c>YYYY-MM</c> or <c>YYYY</c>; <see langword="null"/> when none is known, and the member is
    /// then left out of the answer. It is no moment and has no time zone. It may stand without an end and then means
    /// that the person still studies there.
    /// </summary>
    public string? Start { get; private set; }

    /// <summary>
    /// Gets the end in the same form; <see langword="null"/> when none is known, and the member is then left out of the
    /// answer. It may stand alone and then only says when it ended.
    /// </summary>
    public string? End { get; private set; }

    /// <summary>
    /// Gets the text in its stored form, at least one run; <see langword="null"/> when there is none, and the member is
    /// then left out of the answer. It is never an empty list.
    /// </summary>
    public IReadOnlyList<TextRunResponseDto>? Runs { get; private set; }
}
