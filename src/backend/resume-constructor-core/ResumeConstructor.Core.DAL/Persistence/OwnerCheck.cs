using System;
using System.Globalization;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using ResumeConstructor.Core.Domain.Ownership;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// Checks the owner of every row of user data that a context is about to save. The filter <see cref="OwnerFilter"/>
/// guards what is read; this check guards what is written, so a mistake in later code fails loudly and changes
/// nothing of another account.
/// </summary>
internal static class OwnerCheck
{
    /// <summary>
    /// Throws when a new, changed or deleted row of user data belongs, or belonged when it was read, to another
    /// account than the owner of the context. For a context without an owner that is every such row. The message
    /// names the kind of the row and its key, and no content.
    /// </summary>
    /// <param name="changes">The change tracker of the context, after the changes were detected.</param>
    /// <param name="ownerId">The id of the account the context was opened for, or nothing.</param>
    /// <exception cref="InvalidOperationException">A row belongs to another account.</exception>
    internal static void Run(ChangeTracker changes, Guid? ownerId)
    {
        EntityEntry<IOwnedEntity>? foreign = changes.Entries<IOwnedEntity>().FirstOrDefault(
                predicate: row => IsSaved(row: row) && !IsOwn(row: row, ownerId: ownerId));
        if (foreign is not null)
        {
            throw new InvalidOperationException(
                    message: $"The row {NameOf(row: foreign)} belongs to another account than the one its context "
                            + "was opened for. Nothing was saved.");
        }
    }

    private static bool IsSaved(EntityEntry<IOwnedEntity> row)
    {
        return row.State is EntityState.Added or EntityState.Modified or EntityState.Deleted;
    }

    private static bool IsOwn(EntityEntry<IOwnedEntity> row, Guid? ownerId)
    {
        PropertyEntry<IOwnedEntity, Guid> owner = row.Property<Guid>(propertyName: nameof(IOwnedEntity.AccountId));
        return owner.CurrentValue == ownerId && owner.OriginalValue == ownerId;
    }

    private static string NameOf(EntityEntry<IOwnedEntity> row)
    {
        string[] key =
        [
            .. row.Properties
                    .Where(predicate: property => property.Metadata.IsPrimaryKey())
                    .Select(selector: property => Convert.ToString(
                            value: property.CurrentValue,
                            provider: CultureInfo.InvariantCulture) ?? string.Empty),
        ];
        return $"{row.Metadata.ClrType.Name} ({string.Join(separator: ", ", value: key)})";
    }
}
