using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ResumeConstructor.Core.DAL.Accounts;

/// <summary>
/// Maps <see cref="Account"/> to the table <c>account</c>. Every table, column, key and index is named here, in
/// snake_case, so no name depends on a default of the database provider. The two normalized columns are unique,
/// which keeps one account per address in the database itself. Identity's phone and two-factor members have no
/// column: the product does not use them.
/// </summary>
internal sealed class AccountMapping : IEntityTypeConfiguration<Account>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable(name: "account");
        builder.HasKey(keyExpression: account => account.Id).HasName(name: "pk_account");
        builder.HasIndex(indexExpression: account => account.NormalizedEmail)
                .IsUnique()
                .HasDatabaseName(name: "ux_account_normalized_email");
        builder.HasIndex(indexExpression: account => account.NormalizedUserName)
                .IsUnique()
                .HasDatabaseName(name: "ux_account_normalized_user_name");
        builder.Ignore(propertyExpression: account => account.PhoneNumber);
        builder.Ignore(propertyExpression: account => account.PhoneNumberConfirmed);
        builder.Ignore(propertyExpression: account => account.TwoFactorEnabled);
        ConfigureAddressColumns(builder: builder);
        ConfigureSignInColumns(builder: builder);
        ConfigureOwnColumns(builder: builder);
    }

    private const int AddressMaxLength = 256;

    private const int LanguageMaxLength = 16;

    private static void ConfigureAddressColumns(EntityTypeBuilder<Account> builder)
    {
        builder.Property(propertyExpression: account => account.Id).HasColumnName(name: "id");
        builder.Property(propertyExpression: account => account.UserName)
                .HasColumnName(name: "user_name")
                .HasMaxLength(maxLength: AddressMaxLength)
                .IsRequired();
        builder.Property(propertyExpression: account => account.NormalizedUserName)
                .HasColumnName(name: "normalized_user_name")
                .HasMaxLength(maxLength: AddressMaxLength)
                .IsRequired();
        builder.Property(propertyExpression: account => account.Email)
                .HasColumnName(name: "email")
                .HasMaxLength(maxLength: AddressMaxLength)
                .IsRequired();
        builder.Property(propertyExpression: account => account.NormalizedEmail)
                .HasColumnName(name: "normalized_email")
                .HasMaxLength(maxLength: AddressMaxLength)
                .IsRequired();
        builder.Property(propertyExpression: account => account.EmailConfirmed)
                .HasColumnName(name: "email_confirmed");
    }

    private static void ConfigureSignInColumns(EntityTypeBuilder<Account> builder)
    {
        builder.Property(propertyExpression: account => account.PasswordHash).HasColumnName(name: "password_hash");
        builder.Property(propertyExpression: account => account.SecurityStamp)
                .HasColumnName(name: "security_stamp");
        builder.Property(propertyExpression: account => account.ConcurrencyStamp)
                .HasColumnName(name: "concurrency_stamp")
                .IsConcurrencyToken();
        builder.Property(propertyExpression: account => account.LockoutEnd).HasColumnName(name: "lockout_end");
        builder.Property(propertyExpression: account => account.LockoutEnabled)
                .HasColumnName(name: "lockout_enabled");
        builder.Property(propertyExpression: account => account.AccessFailedCount)
                .HasColumnName(name: "access_failed_count");
    }

    private static void ConfigureOwnColumns(EntityTypeBuilder<Account> builder)
    {
        builder.Property(propertyExpression: account => account.Language)
                .HasColumnName(name: "language")
                .HasMaxLength(maxLength: LanguageMaxLength)
                .IsRequired();
        builder.Property(propertyExpression: account => account.CreatedAt).HasColumnName(name: "created_at");
    }
}
