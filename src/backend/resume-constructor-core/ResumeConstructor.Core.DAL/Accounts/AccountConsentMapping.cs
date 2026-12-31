using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// Maps <see cref="AccountConsent"/> to the table <c>account_consent</c>. Every table, column, key and foreign
/// key is named here, in snake_case. The key is the account, the kind of the document and its version, so one
/// version of one document has one row per account. The rows of an account are deleted with the account.
/// </summary>
internal sealed class AccountConsentMapping : IEntityTypeConfiguration<AccountConsent>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<AccountConsent> builder)
    {
        builder.ToTable(name: "account_consent");
        builder.HasKey(keyExpression: consent => new { consent.AccountId, consent.Kind, consent.Version })
                .HasName(name: "pk_account_consent");
        builder.HasOne<Account>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: consent => consent.AccountId)
                .HasConstraintName(name: "fk_account_consent_account_account_id")
                .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
        builder.Property(propertyExpression: consent => consent.AccountId).HasColumnName(name: "account_id");
        builder.Property(propertyExpression: consent => consent.Kind).HasColumnName(name: "kind");
        builder.Property(propertyExpression: consent => consent.Version)
                .HasColumnName(name: "version")
                .HasMaxLength(maxLength: VersionMaxLength)
                .IsRequired();
        builder.Property(propertyExpression: consent => consent.AcceptedAt).HasColumnName(name: "accepted_at");
    }

    private const int VersionMaxLength = 64;
}
