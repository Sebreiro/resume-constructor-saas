using System;
using ResumeConstructor.Core.Domain.Ownership;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>
/// What one change did to one item, stored in the table <c>change_entry</c>: the state of the item before and after,
/// as JSON text. A stored entry never changes, so the class has no method that changes it.
/// </summary>
internal sealed class ChangeEntry : IOwnedEntity
{
    /// <summary>Initializes a new instance of the <see cref="ChangeEntry"/> class.</summary>
    /// <param name="changeSet">The change the entry belongs to; it gives the owner.</param>
    /// <param name="kind">What the item is.</param>
    /// <param name="itemId">The id of the item.</param>
    /// <param name="before">The state before the change, or nothing for a new item.</param>
    /// <param name="after">The state after the change, or nothing for a deleted item.</param>
    public ChangeEntry(ChangeSet changeSet, ChangedItemKind kind, Guid itemId, string? before, string? after)
    {
        AccountId = changeSet.AccountId;
        ChangeSetId = changeSet.Id;
        Kind = kind;
        ItemId = itemId;
        Before = before;
        After = after;
    }

    /// <inheritdoc />
    public Guid AccountId { get; private set; }

    /// <summary>Gets the id of the change the entry belongs to.</summary>
    public Guid ChangeSetId { get; private set; }

    /// <summary>Gets what the item is.</summary>
    public ChangedItemKind Kind { get; private set; }

    /// <summary>Gets the id of the item: the id of the account for its profile.</summary>
    public Guid ItemId { get; private set; }

    /// <summary>Gets the state of the item before the change, or nothing for a new item.</summary>
    public string? Before { get; private set; }

    /// <summary>Gets the state of the item after the change, or nothing for a deleted item.</summary>
    public string? After { get; private set; }

    [Obsolete(message: "For EF Core only.")]
    private ChangeEntry()
    {
    }
}
