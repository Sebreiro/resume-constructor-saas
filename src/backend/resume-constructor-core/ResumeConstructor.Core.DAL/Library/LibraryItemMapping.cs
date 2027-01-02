using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResumeConstructor.Core.DAL.Accounts;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.Library;

/// <summary>
/// Maps <see cref="LibraryItem"/> and every kind of it to the one table <c>library_item</c>, with what all kinds
/// share; <see cref="LibraryKindMapping"/>, <see cref="FlatKindMapping"/> and <see cref="GroupedKindMapping"/> map the
/// fields of each kind. The column <c>kind</c> tells the kinds apart. The key is the owner with the id, and an item
/// names its parent by both, so the database refuses a parent of another account. That key deletes no row by itself: an
/// item is marked as deleted, and only the deletion of the account removes its rows. The filter
/// <see cref="DeletedFilterName"/> keeps a marked item out of every read.
/// </summary>
internal sealed class LibraryItemMapping : IEntityTypeConfiguration<LibraryItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<LibraryItem> builder)
    {
        builder.ToTable(name: "library_item");
        builder.HasKey(keyExpression: item => new { item.AccountId, item.Id }).HasName(name: "pk_library_item");
        builder.HasDiscriminator(propertyExpression: item => item.Kind)
                .HasValue<Contact>(value: LibraryItemKind.Contact)
                .HasValue<Job>(value: LibraryItemKind.Job)
                .HasValue<Role>(value: LibraryItemKind.Role)
                .HasValue<Bullet>(value: LibraryItemKind.Bullet)
                .HasValue<Summary>(value: LibraryItemKind.Summary)
                .HasValue<SkillGroup>(value: LibraryItemKind.SkillGroup)
                .HasValue<Skill>(value: LibraryItemKind.Skill)
                .HasValue<Education>(value: LibraryItemKind.Education)
                .HasValue<SpokenLanguage>(value: LibraryItemKind.SpokenLanguage)
                .HasValue<Project>(value: LibraryItemKind.Project)
                .HasValue<Certification>(value: LibraryItemKind.Certification)
                .HasValue<CustomSection>(value: LibraryItemKind.CustomSection)
                .HasValue<CustomItem>(value: LibraryItemKind.CustomItem);
        builder.HasQueryFilter(filterKey: DeletedFilterName, filter: item => item.DeletedAt == null);
        builder.HasOne<Account>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: item => item.AccountId)
                .HasConstraintName(name: "fk_library_item_account_account_id")
                .OnDelete(deleteBehavior: DeleteBehavior.Cascade);
        builder.HasOne<LibraryItem>()
                .WithMany()
                .HasForeignKey(foreignKeyExpression: item => new { item.AccountId, item.ParentId })
                .HasConstraintName(name: "fk_library_item_library_item_account_id_parent_id")
                .OnDelete(deleteBehavior: DeleteBehavior.NoAction);
        builder.HasIndex(indexExpression: item => new { item.AccountId, item.ParentId })
                .HasDatabaseName(name: "ix_library_item_account_id_parent_id");
        ConfigureColumns(builder: builder);
    }

    /// <summary>The name of the filter that leaves out the items that are marked as deleted.</summary>
    internal const string DeletedFilterName = "deleted";

    /// <summary>The greatest length of the code of a language.</summary>
    internal const int LanguageMaxLength = 16;

    private static void ConfigureColumns(EntityTypeBuilder<LibraryItem> builder)
    {
        builder.Property(propertyExpression: item => item.AccountId).HasColumnName(name: "account_id");
        builder.Property(propertyExpression: item => item.Id).HasColumnName(name: "id").ValueGeneratedNever();
        builder.Property(propertyExpression: item => item.Kind).HasColumnName(name: "kind");
        builder.Property(propertyExpression: item => item.ParentId).HasColumnName(name: "parent_id");
        builder.Property(propertyExpression: item => item.Position).HasColumnName(name: "position");
        builder.Property(propertyExpression: item => item.Version).HasColumnName(name: "version");
        builder.Property(propertyExpression: item => item.CreatedAt).HasColumnName(name: "created_at");
        builder.Property(propertyExpression: item => item.DeletedAt).HasColumnName(name: "deleted_at");
        builder.Property(propertyExpression: item => item.Language)
                .HasColumnName(name: "language")
                .HasMaxLength(maxLength: LanguageMaxLength);
    }
}
