using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.Library;

/// <summary>
/// Maps <see cref="Profile"/> to the table <c>profile</c>, with the owner as the key, so an account has one profile
/// at most. The row is deleted with the account.
/// </summary>
internal sealed class ProfileMapping : IEntityTypeConfiguration<Profile>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Profile> builder)
    {
        builder.ToTable(name: "profile");
        builder.HasKey(keyExpression: profile => profile.AccountId).HasName(name: "pk_profile");
        builder.HasOne<Account>()
                .WithOne()
                .HasForeignKey<Profile>(foreignKeyExpression: profile => profile.AccountId)
                .HasConstraintName(name: "fk_profile_account_account_id")
                .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
        builder.Property(propertyExpression: profile => profile.AccountId)
                .HasColumnName(name: "account_id")
                .ValueGeneratedNever();
        builder.Property(propertyExpression: profile => profile.FullName)
                .HasColumnName(name: "full_name")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength)
                .IsRequired();
        builder.Property(propertyExpression: profile => profile.Location)
                .HasColumnName(name: "location")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
        builder.Property(propertyExpression: profile => profile.Version).HasColumnName(name: "version");
        builder.Property(propertyExpression: profile => profile.Language)
                .HasColumnName(name: "language")
                .HasMaxLength(maxLength: LibraryItemMapping.LanguageMaxLength);
    }
}
