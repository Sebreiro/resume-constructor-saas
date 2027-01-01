using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.DAL.Library;

/// <summary>
/// Maps the fields of each kind of item to columns of the table <c>library_item</c>. Each field has a column of its
/// own, named after its kind. Every one of them can be empty in the database, because the rows of the other kinds
/// have no value there; the domain sees to it that a required one is filled.
/// </summary>
internal sealed class LibraryKindMapping
        : IEntityTypeConfiguration<Contact>,
        IEntityTypeConfiguration<Job>,
        IEntityTypeConfiguration<Role>,
        IEntityTypeConfiguration<Bullet>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Contact> builder)
    {
        builder.Property(propertyExpression: contact => contact.Type).HasColumnName(name: "contact_type");
        builder.Property(propertyExpression: contact => contact.Value)
                .HasColumnName(name: "contact_value")
                .HasMaxLength(maxLength: LinkAddress.MaxLength);
        builder.Property(propertyExpression: contact => contact.Label)
                .HasColumnName(name: "contact_label")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
    }

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Job> builder)
    {
        builder.Property(propertyExpression: job => job.Company)
                .HasColumnName(name: "company")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
        builder.Property(propertyExpression: job => job.Description)
                .HasColumnName(name: "job_description")
                .HasMaxLength(maxLength: LibraryLimits.MaxDescriptionLength);
    }

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.Property(propertyExpression: role => role.Title)
                .HasColumnName(name: "role_title")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
        builder.Property(propertyExpression: role => role.Start)
                .HasColumnName(name: "role_start")
                .HasConversion<PartialDateConverter>()
                .HasMaxLength(maxLength: PartialDateConverter.MaxLength);
        builder.Property(propertyExpression: role => role.End)
                .HasColumnName(name: "role_end")
                .HasConversion<PartialDateConverter>()
                .HasMaxLength(maxLength: PartialDateConverter.MaxLength);
        builder.Property(propertyExpression: role => role.Location)
                .HasColumnName(name: "role_location")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
    }

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Bullet> builder)
    {
        builder.Property(propertyExpression: bullet => bullet.Text)
                .HasColumnName(name: "bullet_text")
                .HasConversion<FormattedTextConverter>();
    }
}
