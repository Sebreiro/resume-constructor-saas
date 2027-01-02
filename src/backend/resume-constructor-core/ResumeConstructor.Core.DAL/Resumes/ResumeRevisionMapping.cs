using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.Domain.Resumes;

namespace ResumeConstructor.Core.DAL.Resumes;

/// <summary>
/// Maps <see cref="ResumeRevision"/> to the table <c>resume_revision</c>, with the owner and the resume as the key. The
/// revision is a concurrency token: a save that read an older one is refused. The row is deleted with the account.
/// </summary>
internal sealed class ResumeRevisionMapping : IEntityTypeConfiguration<ResumeRevision>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ResumeRevision> builder)
    {
        builder.ToTable(name: "resume_revision");
        builder.HasKey(keyExpression: counter => new { counter.AccountId, counter.ResumeId })
                .HasName(name: "pk_resume_revision");
        builder.HasOne<Account>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: counter => counter.AccountId)
                .HasConstraintName(name: "fk_resume_revision_account_account_id")
                .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
        builder.HasOne<Resume>()
                .WithOne()
                .HasForeignKey<ResumeRevision>(
                        foreignKeyExpression: counter => new { counter.AccountId, counter.ResumeId })
                .HasConstraintName(name: "fk_resume_revision_resume_account_id_resume_id")
                .OnDelete(deleteBehavior: DeleteBehavior.NoAction);
        builder.Property(propertyExpression: counter => counter.AccountId)
                .HasColumnName(name: "account_id")
                .ValueGeneratedNever();
        builder.Property(propertyExpression: counter => counter.ResumeId)
                .HasColumnName(name: "resume_id")
                .ValueGeneratedNever();
        builder.Property(propertyExpression: counter => counter.Revision)
                .HasColumnName(name: "revision")
                .IsConcurrencyToken();
    }
}
