using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.Domain.Resumes;

namespace ResumeConstructor.Core.DAL.Resumes;

/// <summary>
/// Maps <see cref="ResumeSection"/> to the table <c>resume_section</c>, which holds the places of the fixed sections
/// only. A unique index holds one row for a section in one resume. A row names its resume together with the owner, and
/// that key deletes no row by itself.
/// </summary>
internal sealed class ResumeSectionMapping : IEntityTypeConfiguration<ResumeSection>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ResumeSection> builder)
    {
        builder.ToTable(name: "resume_section");
        builder.HasKey(keyExpression: row => new { row.AccountId, row.Id }).HasName(name: "pk_resume_section");
        builder.HasOne<Account>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: row => row.AccountId)
                .HasConstraintName(name: "fk_resume_section_account_account_id")
                .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
        builder.HasOne<Resume>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: row => new { row.AccountId, row.ResumeId })
                .HasConstraintName(name: "fk_resume_section_resume_account_id_resume_id")
                .OnDelete(deleteBehavior: DeleteBehavior.NoAction);
        builder.HasIndex(indexExpression: row => new { row.AccountId, row.ResumeId, row.Section })
                .IsUnique()
                .HasDatabaseName(name: "ix_resume_section_account_id_resume_id_section");
        builder.Property(propertyExpression: row => row.AccountId).HasColumnName(name: "account_id");
        builder.Property(propertyExpression: row => row.Id).HasColumnName(name: "id").ValueGeneratedNever();
        builder.Property(propertyExpression: row => row.ResumeId).HasColumnName(name: "resume_id");
        builder.Property(propertyExpression: row => row.Section).HasColumnName(name: "section");
        builder.Property(propertyExpression: row => row.Position).HasColumnName(name: "position");
    }
}
