using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// Maps <see cref="AccountMailStamp"/> to the table <c>account_mail_stamp</c>. Every table, column, key and
/// foreign key is named here, in snake_case. The key is the account and the kind of the e-mail, so an account has
/// one row per kind. The rows of an account are deleted with the account.
/// </summary>
internal sealed class AccountMailStampMapping : IEntityTypeConfiguration<AccountMailStamp>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AccountMailStamp> builder)
    {
        builder.ToTable(name: "account_mail_stamp");
        builder.HasKey(keyExpression: stamp => new { stamp.AccountId, stamp.Kind })
                .HasName(name: "pk_account_mail_stamp");
        builder.HasOne<Account>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: stamp => stamp.AccountId)
                .HasConstraintName(name: "fk_account_mail_stamp_account_account_id")
                .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
        builder.Property(propertyExpression: stamp => stamp.AccountId).HasColumnName(name: "account_id");
        builder.Property(propertyExpression: stamp => stamp.Kind).HasColumnName(name: "kind");
        builder.Property(propertyExpression: stamp => stamp.LastQueuedAt).HasColumnName(name: "last_queued_at");
    }
}
