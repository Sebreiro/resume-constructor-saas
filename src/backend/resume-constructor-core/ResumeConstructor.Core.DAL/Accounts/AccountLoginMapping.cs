using System;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// Maps Identity's login entity to the table <c>account_login</c>: the link between an account and an account at
/// an identity provider. Every table, column, key, index and foreign key is named here, in snake_case. The key is
/// the provider name and the subject, so one account at a provider is linked to at most one account; the unique
/// index on the account and the provider name gives one account at most one link per provider. The rows of an
/// account are deleted with the account. The display name that Identity's entity has is not stored, so the table
/// holds nothing of the provider's account but its subject.
/// </summary>
internal sealed class AccountLoginMapping : IEntityTypeConfiguration<IdentityUserLogin<Guid>>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<IdentityUserLogin<Guid>> builder)
    {
        builder.ToTable(name: "account_login");
        builder.HasKey(keyExpression: login => new { login.LoginProvider, login.ProviderKey })
                .HasName(name: "pk_account_login");
        builder.HasOne<Account>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: login => login.UserId)
                .HasConstraintName(name: "fk_account_login_account_account_id")
                .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
        builder.HasIndex(indexExpression: login => new { login.UserId, login.LoginProvider })
                .IsUnique()
                .HasDatabaseName(name: "ux_account_login_account_id_login_provider");
        builder.Property(propertyExpression: login => login.LoginProvider)
                .HasColumnName(name: "login_provider")
                .HasMaxLength(maxLength: LoginProviderMaxLength);
        builder.Property(propertyExpression: login => login.ProviderKey)
                .HasColumnName(name: "provider_key")
                .HasMaxLength(maxLength: ProviderKeyMaxLength);
        builder.Property(propertyExpression: login => login.UserId).HasColumnName(name: "account_id");
        builder.Ignore(propertyExpression: login => login.ProviderDisplayName);
    }

    private const int LoginProviderMaxLength = 32;
    private const int ProviderKeyMaxLength = 255;
}
