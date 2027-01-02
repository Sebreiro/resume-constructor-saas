using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.DAL.Library;
using ResumeConstructor.Core.Domain.Resumes;

namespace ResumeConstructor.Core.DAL.Resumes;

/// <summary>
/// Maps <see cref="Resume"/> to the table <c>resume</c>. The key is the owner with the id, and every table of a resume
/// names it by both. A resume is marked as deleted and stays stored with its rows; only the deletion of the account
/// removes them. The filter <see cref="LibraryItemMapping.DeletedFilterName"/> keeps a marked resume out of every read.
/// </summary>
internal sealed class ResumeMapping : IEntityTypeConfiguration<Resume>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Resume> builder)
    {
        builder.ToTable(name: "resume");
        builder.HasKey(keyExpression: resume => new { resume.AccountId, resume.Id }).HasName(name: "pk_resume");
        builder.HasQueryFilter(
                filterKey: LibraryItemMapping.DeletedFilterName,
                filter: resume => resume.DeletedAt == null);
        builder.HasOne<Account>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: resume => resume.AccountId)
                .HasConstraintName(name: "fk_resume_account_account_id")
                .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
        builder.Property(propertyExpression: resume => resume.AccountId).HasColumnName(name: "account_id");
        builder.Property(propertyExpression: resume => resume.Id).HasColumnName(name: "id").ValueGeneratedNever();
        builder.Property(propertyExpression: resume => resume.Name)
                .HasColumnName(name: "name")
                .HasMaxLength(maxLength: ResumeLimits.MaxNameLength);
        builder.Property(propertyExpression: resume => resume.Version).HasColumnName(name: "version");
        builder.Property(propertyExpression: resume => resume.CreatedAt).HasColumnName(name: "created_at");
        builder.Property(propertyExpression: resume => resume.DeletedAt).HasColumnName(name: "deleted_at");
    }
}
