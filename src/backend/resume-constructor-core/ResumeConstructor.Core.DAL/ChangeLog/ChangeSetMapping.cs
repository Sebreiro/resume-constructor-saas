using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResumeConstructor.Core.DAL.Accounts;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>
/// Maps <see cref="ChangeSet"/> to the table <c>change_set</c>. The key is the owner with the id. A number is used
/// once inside a scope, so of two changes that took the same number the database stores one. The rows are deleted with
/// the account.
/// </summary>
internal sealed class ChangeSetMapping : IEntityTypeConfiguration<ChangeSet>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ChangeSet> builder)
    {
        builder.ToTable(name: "change_set");
        builder.HasKey(keyExpression: set => new { set.AccountId, set.Id }).HasName(name: "pk_change_set");
        builder.HasIndex(indexExpression: set => new { set.AccountId, set.Scope, set.ScopeId, set.Number })
                .IsUnique()
                .HasDatabaseName(name: "ix_change_set_account_id_scope_scope_id_number");
        builder.HasOne<Account>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: set => set.AccountId)
                .HasConstraintName(name: "fk_change_set_account_account_id")
                .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
        builder.Property(propertyExpression: set => set.AccountId).HasColumnName(name: "account_id");
        builder.Property(propertyExpression: set => set.Id).HasColumnName(name: "id").ValueGeneratedNever();
        builder.Property(propertyExpression: set => set.Scope).HasColumnName(name: "scope");
        builder.Property(propertyExpression: set => set.ScopeId).HasColumnName(name: "scope_id");
        builder.Property(propertyExpression: set => set.Number).HasColumnName(name: "number");
        builder.Property(propertyExpression: set => set.Action).HasColumnName(name: "action");
        builder.Property(propertyExpression: set => set.CreatedAt).HasColumnName(name: "created_at");
    }
}
