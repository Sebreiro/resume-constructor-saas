using System.Collections.Generic;
using ResumeConstructor.Core.Domain.Resumes;

namespace ResumeConstructor.Core.DAL.Abstractions.Resumes;

/// <summary>One resume with its rows, as it is stored at one revision.</summary>
public sealed class StoredResume
{
    /// <summary>Initializes a new instance of the <see cref="StoredResume"/> class.</summary>
    /// <param name="resume">The resume itself.</param>
    /// <param name="items">Every row about an item of the library.</param>
    /// <param name="sections">Every row about a fixed section.</param>
    /// <param name="revision">How many changes of the resume were stored.</param>
    public StoredResume(
            Resume resume,
            IReadOnlyList<ResumeItem> items,
            IReadOnlyList<ResumeSection> sections,
            int revision)
    {
        Resume = resume;
        Items = items;
        Sections = sections;
        Revision = revision;
    }

    /// <summary>Gets the resume itself.</summary>
    public Resume Resume { get; }

    /// <summary>
    /// Gets every row about an item of the library, in any order. A row about an item that was deleted in the library
    /// is one of them.
    /// </summary>
    public IReadOnlyList<ResumeItem> Items { get; }

    /// <summary>Gets every row about a fixed section, in any order.</summary>
    public IReadOnlyList<ResumeSection> Sections { get; }

    /// <summary>
    /// Gets how many changes of the resume were stored, its creation counted. The number tells which of two readings of
    /// one resume is the newer one. The domain does not know it.
    /// </summary>
    public int Revision { get; }
}
