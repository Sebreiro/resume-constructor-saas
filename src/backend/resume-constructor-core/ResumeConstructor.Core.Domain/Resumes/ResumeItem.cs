using System;
using ResumeConstructor.Core.Domain.Ownership;

namespace ResumeConstructor.Core.Domain.Resumes;

/// <summary>
/// What one resume says about one item of the library: whether it is in, and where it stands. It names the item by its
/// id and holds no text, no date and no name of it. A resume has at most one such row for an item, and an item without
/// a row is one the resume says nothing about. Only <see cref="UserResume"/> makes and changes a row.
/// </summary>
public sealed class ResumeItem : IOwnedEntity
{
    /// <inheritdoc/>
    public Guid AccountId { get; private set; }

    /// <summary>Gets the id of the row.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the id of the resume that says it.</summary>
    public Guid ResumeId { get; private set; }

    /// <summary>Gets the id of the library item it is about.</summary>
    public Guid ItemId { get; private set; }

    /// <summary>
    /// Gets the word of the resume on the tick. It has three states: true when the user put the item in, false when the
    /// user left it out, and nothing when the resume has no word on it, as for an item that only got a place.
    /// </summary>
    public bool? IsShown { get; private set; }

    /// <summary>
    /// Gets the place of the item in its list, from 1 on, or nothing when the resume gave it none. An own section
    /// counts in one sequence with the places of <see cref="ResumeSection"/>.
    /// </summary>
    public int? Position { get; private set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResumeItem"/> class that has no word on the tick and no place.
    /// </summary>
    /// <param name="id">The id of the row.</param>
    /// <param name="resume">The resume that says it.</param>
    /// <param name="itemId">The id of the library item.</param>
    internal ResumeItem(Guid id, Resume resume, Guid itemId)
    {
        AccountId = resume.AccountId;
        Id = id;
        ResumeId = resume.Id;
        ItemId = itemId;
    }

    /// <summary>Says whether the item is in. Its place stays.</summary>
    /// <param name="isShown">True to put the item in, false to leave it out.</param>
    /// <returns>True when the row said something else before.</returns>
    internal bool Show(bool isShown)
    {
        bool hasChanged = IsShown != isShown;
        IsShown = isShown;
        return hasChanged;
    }

    /// <summary>Puts the item at a place of its list. The word on its tick stays.</summary>
    /// <param name="position">The place, from 1 on.</param>
    /// <returns>True when the item had another place or none before.</returns>
    internal bool MoveTo(int position)
    {
        bool isMoved = Position != position;
        Position = position;
        return isMoved;
    }

    [Obsolete(message: "For EF Core only.")]
    private ResumeItem()
    {
    }
}
