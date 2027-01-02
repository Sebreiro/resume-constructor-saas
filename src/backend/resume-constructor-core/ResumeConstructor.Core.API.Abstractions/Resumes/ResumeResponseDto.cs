using System;
using System.Collections.Generic;

namespace ResumeConstructor.Core.API.Abstractions.Resumes;

/// <summary>
/// A stored resume: its own values, and what it says about the items of the library and about the sections. It holds
/// what is stored and nothing that is worked out from it: no text of an item, no title, no order of a list and no word
/// on an item that is new. The web app works these out from this answer and the one of <c>GET /api/library</c>.
/// </summary>
public sealed class ResumeResponseDto
{
    /// <summary>Initializes a new instance of the <see cref="ResumeResponseDto"/> class.</summary>
    /// <param name="id">The id of the resume.</param>
    /// <param name="name">The name of the resume.</param>
    /// <param name="version">The version of the resume.</param>
    /// <param name="createdAt">The moment the resume was made.</param>
    /// <param name="revision">The number of the last change of the resume.</param>
    /// <param name="items">What the resume says about items of the library. The list may be empty.</param>
    /// <param name="sections">What the resume says about the fixed sections. The list may be empty.</param>
    public ResumeResponseDto(
            Guid id,
            string name,
            int version,
            DateTimeOffset createdAt,
            int revision,
            IReadOnlyList<ResumeItemResponseDto> items,
            IReadOnlyList<ResumeSectionResponseDto> sections)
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
    /// Gets the version of the resume, which the next rename or deletion names. Showing an item, leaving one out and
    /// a new order do not raise it.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the resume was made. No change of the resume changes it.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Gets the number of the last change of the resume, which every change raises. Of two answers the one with the
    /// higher number is the newer one.
    /// </summary>
    public int Revision { get; private set; }

    /// <summary>
    /// Gets what the resume says about items of the library, one row for each item. The list may be empty, is never
    /// missing and is in no order that means something.
    /// </summary>
    public IReadOnlyList<ResumeItemResponseDto> Items { get; private set; }

    /// <summary>
    /// Gets what the resume says about the fixed sections, one row for each section. The list may be empty, is never
    /// missing and is in no order that means something.
    /// </summary>
    public IReadOnlyList<ResumeSectionResponseDto> Sections { get; private set; }
}
