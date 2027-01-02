using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.Library;

/// <summary>
/// Maps the fields of the skill groups with their skills and of the custom sections with their items. Each field has a
/// column of its own in the table <c>library_item</c>, named after its kind. Every one of them can be empty in the
/// database, as <see cref="LibraryKindMapping"/> says. The parent of a skill and of an item is the column that
/// <see cref="LibraryItemMapping"/> maps for all kinds.
/// </summary>
internal sealed class GroupedKindMapping
        : IEntityTypeConfiguration<SkillGroup>,
        IEntityTypeConfiguration<Skill>,
        IEntityTypeConfiguration<CustomSection>,
        IEntityTypeConfiguration<CustomItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SkillGroup> builder)
    {
        builder.Property(propertyExpression: group => group.Name)
                .HasColumnName(name: "skill_group_name")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
    }

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Skill> builder)
    {
        builder.Property(propertyExpression: skill => skill.Name)
                .HasColumnName(name: "skill_name")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
    }

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CustomSection> builder)
    {
        builder.Property(propertyExpression: section => section.Title)
                .HasColumnName(name: "custom_section_title")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
    }

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CustomItem> builder)
    {
        builder.Property(propertyExpression: item => item.Title)
                .HasColumnName(name: "custom_item_title")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
        builder.Property(propertyExpression: item => item.Subtitle)
                .HasColumnName(name: "custom_item_subtitle")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
        builder.Property(propertyExpression: item => item.Start)
                .HasColumnName(name: "custom_item_start")
                .HasConversion<PartialDateConverter>()
                .HasMaxLength(maxLength: PartialDateConverter.MaxLength);
        builder.Property(propertyExpression: item => item.End)
                .HasColumnName(name: "custom_item_end")
                .HasConversion<PartialDateConverter>()
                .HasMaxLength(maxLength: PartialDateConverter.MaxLength);
        builder.Property(propertyExpression: item => item.Text)
                .HasColumnName(name: "custom_item_text")
                .HasConversion<FormattedTextConverter>();
    }
}
