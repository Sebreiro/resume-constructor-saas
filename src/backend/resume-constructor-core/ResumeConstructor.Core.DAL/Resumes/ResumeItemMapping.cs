using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Resumes;

namespace ResumeConstructor.Core.DAL.Resumes;

/// <summary>
/// Maps <see cref="ResumeItem"/> to the table <c>resume_item</c>. A unique index holds one row for an item in one
/// resume. A row names its resume and its item together with the owner, so the database refuses one that names a resume
/// or an item of another account. Both keys delete no row by themselves: a resume and an item are marked as deleted,
/// and only the deletion of the account removes the rows.
/// </summary>
internal sealed class ResumeItemMapping : IEntityTypeConfiguration<ResumeItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ResumeItem> builder)
    {
        builder.ToTable(name: "resume_item");
        builder.HasKey(keyExpression: row => new { row.AccountId, row.Id }).HasName(name: "pk_resume_item");
        builder.HasOne<Account>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: row => row.AccountId)
                .HasConstraintName(name: "fk_resume_item_account_account_id")
                .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
        builder.HasOne<Resume>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: row => new { row.AccountId, row.ResumeId })
                .HasConstraintName(name: "fk_resume_item_resume_account_id_resume_id")
                .OnDelete(deleteBehavior: DeleteBehavior.NoAction);
        builder.HasOne<LibraryItem>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: row => new { row.AccountId, row.ItemId })
                .HasConstraintName(name: "fk_resume_item_library_item_account_id_item_id")
                .OnDelete(deleteBehavior: DeleteBehavior.NoAction);
        builder.HasIndex(indexExpression: row => new { row.AccountId, row.ResumeId, row.ItemId })
                .IsUnique()
                .HasDatabaseName(name: "ix_resume_item_account_id_resume_id_item_id");
        builder.HasIndex(indexExpression: row => new { row.AccountId, row.ItemId })
                .HasDatabaseName(name: "ix_resume_item_account_id_item_id");
        builder.Property(propertyExpression: row => row.AccountId).HasColumnName(name: "account_id");
        builder.Property(propertyExpression: row => row.Id).HasColumnName(name: "id").ValueGeneratedNever();
        builder.Property(propertyExpression: row => row.ResumeId).HasColumnName(name: "resume_id");
        builder.Property(propertyExpression: row => row.ItemId).HasColumnName(name: "item_id");
        builder.Property(propertyExpression: row => row.IsShown).HasColumnName(name: "is_shown");
        builder.Property(propertyExpression: row => row.Position).HasColumnName(name: "position");
    }
}
