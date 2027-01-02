using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using ResumeConstructor.Core.DAL.Library;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>
/// Writes the record of a change inside the save that stores the change. It is the one place that makes a row of the
/// change log: it compares the rows the context holds with what was read, so no feature writes its own record and none
/// can forget it. The rows, the revision of the library and the record are stored by one save, or none of them is.
/// </summary>
internal static class ChangeCapture
{
    /// <summary>
    /// Adds the record of what a context is about to save: the revision is raised by one, and a change with that
    /// number gets one entry for each new, changed or deleted row that is recorded. A save that changes no recorded
    /// row gets no record. A row of the log that is in the save already, before the record is made, was made by
    /// somebody else or is left from a save that failed, so it is refused. So is a counter whose revision somebody
    /// else changed, or that is deleted: each revision is the number of one change. The messages name the kind of a row
    /// and no content.
    /// </summary>
    /// <param name="changes">The change tracker of the context, after the changes were detected.</param>
    /// <param name="ownerId">The id of the account the context was opened for, or nothing.</param>
    /// <param name="stamp">What the change says about itself, or nothing when nobody named an action.</param>
    /// <exception cref="InvalidOperationException">
    /// The save has a row of the log already, or it changes or deletes the counter of the library by itself, or a
    /// recorded row changes and nobody named an action, or the context does not hold the counter of the library.
    /// </exception>
    internal static void Run(ChangeTracker changes, Guid? ownerId, ChangeStamp? stamp)
    {
        RefuseRowsOfTheLog(changes: changes);
        RefuseCounterChangedByHand(changes: changes);
        EntityEntry[] rows = [.. changes.Entries().Where(predicate: IsRecordedChange)];
        if (rows.Length == 0)
        {
            return;
        }

        if (stamp is null)
        {
            throw new InvalidOperationException(
                    message: $"A {rows[0].Metadata.ClrType.Name} is saved without an action, so its change would have "
                            + "no record. Nothing was saved.");
        }

        ChangeSet set = NewSet(counter: CounterOf(changes: changes, ownerId: ownerId), stamp: stamp);
        ChangeEntry[] entries = [.. rows.Select(selector: row => NewEntry(set: set, row: row))];
        changes.Context.Add(entity: set);
        changes.Context.AddRange(entities: entries);
    }

    private static void RefuseRowsOfTheLog(ChangeTracker changes)
    {
        EntityEntry? row = changes.Entries().FirstOrDefault(predicate: entry =>
                entry.Entity is ChangeSet or ChangeEntry
                        && entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);
        if (row is not null)
        {
            throw new InvalidOperationException(
                    message: $"A {row.Metadata.ClrType.Name} of the change log is made only by the save that it "
                            + "records, and it never changes. Nothing was saved.");
        }
    }

    private static void RefuseCounterChangedByHand(ChangeTracker changes)
    {
        if (changes.Entries<LibraryCounter>().Any(predicate: IsChangedByHand))
        {
            throw new InvalidOperationException(
                    message: $"A {nameof(LibraryCounter)} is raised only by the save that records a change, and it is "
                            + "never deleted. Nothing was saved.");
        }
    }

    /// <summary>
    /// Tells whether a counter is deleted or has another revision than the stored one, which is zero for a new counter.
    /// </summary>
    private static bool IsChangedByHand(EntityEntry<LibraryCounter> counter)
    {
        PropertyEntry<LibraryCounter, int> revision = counter.Property(propertyExpression: row => row.Revision);
        int stored = counter.State is EntityState.Added ? 0 : revision.OriginalValue;
        return counter.State is EntityState.Deleted || revision.CurrentValue != stored;
    }

    private static bool IsRecordedChange(EntityEntry row)
    {
        return StateWriters.Find(rowType: row.Metadata.ClrType) is not null
                && (row.State is EntityState.Added or EntityState.Deleted
                        || (row.State is EntityState.Modified && row.Properties.Any(predicate: HasOtherValue)));
    }

    private static bool HasOtherValue(PropertyEntry property)
    {
        return !property.Metadata.GetValueComparer().Equals(
                left: property.OriginalValue,
                right: property.CurrentValue);
    }

    /// <summary>
    /// Finds the counter of the library among the rows of the context. It is never read here: a revision that is read
    /// after the items would hide a save that came in between.
    /// </summary>
    private static LibraryCounter CounterOf(ChangeTracker changes, Guid? ownerId)
    {
        EntityEntry<LibraryCounter> counter = changes.Entries<LibraryCounter>()
                .FirstOrDefault(predicate: row => row.Entity.AccountId == ownerId)
                ?? throw new InvalidOperationException(
                        message: "A library is changed in a context that did not read its counter first. Nothing was "
                                + "saved.");
        counter.Entity.RaiseRevision();
        counter.DetectChanges();
        return counter.Entity;
    }

    private static ChangeSet NewSet(LibraryCounter counter, ChangeStamp stamp)
    {
        return new ChangeSet(
                accountId: counter.AccountId,
                id: Guid.CreateVersion7(timestamp: stamp.ChangedAt),
                scope: stamp.Scope,
                scopeId: counter.AccountId,
                number: counter.Revision,
                action: stamp.Action,
                createdAt: stamp.ChangedAt);
    }

    private static ChangeEntry NewEntry(ChangeSet set, EntityEntry row)
    {
        IStateWriter writer = StateWriters.Find(rowType: row.Metadata.ClrType)
                ?? throw new KeyNotFoundException(message: $"No writer knows a {row.Metadata.ClrType.Name}.");
        string? before = row.State is EntityState.Added
                ? null
                : StateOf(writer: writer, row: row.OriginalValues.ToObject());
        string? after = row.State is EntityState.Deleted ? null : StateOf(writer: writer, row: row.Entity);
        if (before is null && after is null)
        {
            throw new InvalidOperationException(
                    message: $"A deleted {row.Metadata.ClrType.Name} cannot change, because no record could show it. "
                            + "Nothing was saved.");
        }

        return new ChangeEntry(
                changeSet: set,
                kind: writer.Kind,
                itemId: writer.IdOf(row: row.Entity),
                before: before,
                after: after);
    }

    /// <summary>
    /// Makes the state of a row, or nothing for an item that is marked as deleted. So the deletion of an item has no
    /// state after it, and an item that comes back has none before it.
    /// </summary>
    private static string? StateOf(IStateWriter writer, object row)
    {
        return row is LibraryItem { DeletedAt: not null } ? null : StateWriters.Write(writer: writer, row: row);
    }
}
