using System;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.Domain.Resumes;

/// <summary>
/// One item of the library that is not deleted, as a resume knows it: which item it is, its kind and what it stands
/// under. All of them together are the outline of the library, the only thing a resume is told about it.
/// </summary>
public sealed record OutlineItem
{
    /// <summary>Creates the entry of an item.</summary>
    /// <param name="id">The id of the item.</param>
    /// <param name="kind">The kind of the item.</param>
    /// <param name="parentId">The id of the item it stands under, or nothing.</param>
    public OutlineItem(Guid id, LibraryItemKind kind, Guid? parentId)
    {
        Id = id;
        Kind = kind;
        ParentId = parentId;
    }

    /// <summary>Gets the id of the item.</summary>
    public Guid Id { get; }

    /// <summary>Gets the kind of the item.</summary>
    public LibraryItemKind Kind { get; }

    /// <summary>Gets the id of the item it stands under, or nothing for a kind without a parent.</summary>
    public Guid? ParentId { get; }
}
