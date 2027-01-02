using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResumeConstructor.Core.DAL.Accounts;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>
/// Maps <see cref="ChangeEntry"/> to the table <c>change_entry</c>. The key is the owner, the change, the kind and the
/// id of the item, so a change has one entry for an item. An entry names its change by the owner with the id, so the
/// database refuses a change of another account. That key deletes no row by itself; the rows are deleted with the
/// account. An entry has no foreign key to its item, because it can be about more than one table.
/// </summary>
internal sealed class ChangeEntryMapping : IEntityTypeConfiguration<ChangeEntry>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ChangeEntry> builder)
    {
        builder.ToTable(name: "change_entry");
        builder.HasKey(keyExpression: entry => new { entry.AccountId, entry.ChangeSetId, entry.Kind, entry.ItemId })
                .HasName(name: "pk_change_entry");
        builder.HasOne<Account>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: entry => entry.AccountId)
                .HasConstraintName(name: "fk_change_entry_account_account_id")
                .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
        builder.HasOne<ChangeSet>()
                .WithMany(navigationExpression: set => set.Entries)
                .HasForeignKey(foreignKeyExpression: entry => new { entry.AccountId, entry.ChangeSetId })
                .HasConstraintName(name: "fk_change_entry_change_set_account_id_change_set_id")
                .OnDelete(deleteBehavior: DeleteBehavior.NoAction);
        builder.Property(propertyExpression: entry => entry.AccountId).HasColumnName(name: "account_id");
        builder.Property(propertyExpression: entry => entry.ChangeSetId).HasColumnName(name: "change_set_id");
        builder.Property(propertyExpression: entry => entry.Kind).HasColumnName(name: "kind");
        builder.Property(propertyExpression: entry => entry.ItemId).HasColumnName(name: "item_id");
        builder.Property(propertyExpression: entry => entry.Before).HasColumnName(name: "before");
        builder.Property(propertyExpression: entry => entry.After).HasColumnName(name: "after");
    }
}
