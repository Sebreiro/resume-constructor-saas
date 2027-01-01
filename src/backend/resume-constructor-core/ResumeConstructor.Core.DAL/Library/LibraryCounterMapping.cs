using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResumeConstructor.Core.DAL.Accounts;

namespace ResumeConstructor.Core.DAL.Library;

/// <summary>
/// Maps <see cref="LibraryCounter"/> to the table <c>library</c>, with the owner as the key. The revision is a
/// concurrency token: a save that read an older one is refused. The row is deleted with the account.
/// </summary>
internal sealed class LibraryCounterMapping : IEntityTypeConfiguration<LibraryCounter>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<LibraryCounter> builder)
    {
        builder.ToTable(name: "library");
        builder.HasKey(keyExpression: counter => counter.AccountId).HasName(name: "pk_library");
        builder.HasOne<Account>()
                .WithOne()
                .HasForeignKey<LibraryCounter>(foreignKeyExpression: counter => counter.AccountId)
                .HasConstraintName(name: "fk_library_account_account_id")
                .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
        builder.Property(propertyExpression: counter => counter.AccountId)
                .HasColumnName(name: "account_id")
                .ValueGeneratedNever();
        builder.Property(propertyExpression: counter => counter.Revision)
                .HasColumnName(name: "revision")
                .IsConcurrencyToken();
    }
}
