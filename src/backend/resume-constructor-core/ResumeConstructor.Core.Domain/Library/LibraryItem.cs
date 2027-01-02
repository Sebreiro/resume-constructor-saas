using System;
using ResumeConstructor.Core.Domain.Ownership;

namespace ResumeConstructor.Core.Domain.Library;

/// <summary>
/// One item of a library: everything a resume can show or leave out. It holds what every kind of item has; each kind
/// adds its own fields. Only <see cref="UserLibrary"/> makes and changes an item. The id, the owner, the kind and the
/// parent never change, and an item that is deleted is marked and stays stored.
/// </summary>
public abstract class LibraryItem : IOwnedEntity
{
    /// <summary>The version of a new item.</summary>
    public const int FirstVersion = 1;

    /// <summary>
    /// Gets the id of the item. A resume refers to the item by it, so it is never given to another one.
    /// </summary>
    public Guid Id { get; private set; }

    /// <inheritdoc/>
    public Guid AccountId { get; private set; }

    /// <summary>Gets the kind of the item.</summary>
    public LibraryItemKind Kind { get; private set; }

    /// <summary>
    /// Gets the id of the item this one stands under: a job for a role, a role for a bullet, a skill group for a skill
    /// and a custom section for a custom item. Every other kind has none.
    /// </summary>
    public Guid? ParentId { get; private set; }

    /// <summary>
    /// Gets the place of the item among the items of its kind under its parent. A list is read by this number and
    /// then by the id; the numbers of a list need not follow each other.
    /// </summary>
    public int Position { get; private set; }

    /// <summary>
    /// Gets the version of the item, from <see cref="FirstVersion"/> on. It is raised by one when an own field of
    /// the item changes, and neither by a move nor by a deletion.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>Gets the moment the item was made.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets the moment the item was deleted, or nothing for an item that is in the library.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    /// <summary>
    /// Gets the language of the texts of the item. It is always empty: the slot is kept for texts in more than one
    /// language.
    /// </summary>
    public string? Language { get; private set; }

    /// <summary>Puts the item at another place of its list. Its version stays.</summary>
    /// <param name="position">The new position.</param>
    /// <returns>True when the item had another position before.</returns>
    internal bool MoveTo(int position)
    {
        bool isMoved = position != Position;
        Position = position;
        return isMoved;
    }

    /// <summary>Marks the item as deleted. Its version stays.</summary>
    /// <param name="deletedAt">The moment of the deletion.</param>
    internal void MarkDeleted(DateTimeOffset deletedAt)
    {
        DeletedAt = deletedAt;
    }

    private protected LibraryItem(LibraryItemKind kind, ItemSeed seed, Guid accountId, Guid? parentId, int position)
    {
        Kind = kind;
        Id = seed.Id;
        AccountId = accountId;
        ParentId = parentId;
        Position = position;
        Version = FirstVersion;
        CreatedAt = seed.CreatedAt;
    }

    [Obsolete(message: "For EF Core only.")]
    private protected LibraryItem()
    {
    }

    private protected void RaiseVersion()
    {
        Version++;
    }
}
