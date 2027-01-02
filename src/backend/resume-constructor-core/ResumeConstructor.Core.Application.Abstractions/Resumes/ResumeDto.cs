using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.Application.Abstractions.Resumes;

/// <summary>
/// A resume as it is stored: its own values, and what it says about the items of the library and about the sections.
/// Nothing in it is worked out: neither what the resume shows in the end, nor a text or a title of an item.
/// </summary>
public sealed class ResumeDto
{
    /// <summary>Initializes a new instance of the <see cref="ResumeDto"/> class.</summary>
    /// <param name="id">The id of the resume.</param>
    /// <param name="name">The name of the resume.</param>
    /// <param name="version">The version of the resume.</param>
    /// <param name="createdAt">The moment the resume was made.</param>
    /// <param name="revision">How many changes of the resume were stored, its creation counted.</param>
    /// <param name="items">What the resume says about items of the library, in any order.</param>
    /// <param name="sections">What the resume says about the fixed sections, in any order.</param>
    public ResumeDto(
            Guid id,
            string name,
            int version,
            DateTimeOffset createdAt,
            int revision,
            IReadOnlyList<ResumeItemDto> items,
            IReadOnlyList<ResumeSectionDto> sections)
    {
        Id = id;
        Name = name;
        Version = version;
        CreatedAt = createdAt;
        Revision = revision;
        Items = items;
        Sections = sections;
    }

    /// <summary>Gets the id of the resume, which never changes.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the name of the resume. Two resumes may have the same name.</summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the version of the resume, which the next rename or deletion names. A tick and an order do not raise it.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the resume was made.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Gets how many changes of the resume were stored, its creation counted. Of two answers the one with the higher
    /// number is the newer one.
    /// </summary>
    public int Revision { get; private set; }

    /// <summary>
    /// Gets what the resume says about items of the library, one row for each item and in any order. An item without a
    /// row is one the resume says nothing about.
    /// </summary>
    public IReadOnlyList<ResumeItemDto> Items { get; private set; }

    /// <summary>
    /// Gets what the resume says about the fixed sections, one row for each section and in any order. The place of a
    /// section the user made stands in <see cref="Items"/>.
    /// </summary>
    public IReadOnlyList<ResumeSectionDto> Sections { get; private set; }
}
