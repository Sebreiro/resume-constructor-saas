using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Library;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.DAL.Library;

/// <summary>
/// Maps the fields of the kinds that stand directly in the library and have nothing under them: summaries, education
/// entries, spoken languages, projects and certifications. Each field has a column of its own in the table
/// <c>library_item</c>, named after its kind. Every one of them can be empty in the database, as
/// <see cref="LibraryKindMapping"/> says, and an optional text that is missing is stored as empty and never as a list
/// without runs.
/// </summary>
internal sealed class FlatKindMapping
        : IEntityTypeConfiguration<Summary>,
        IEntityTypeConfiguration<Education>,
        IEntityTypeConfiguration<SpokenLanguage>,
        IEntityTypeConfiguration<Project>,
        IEntityTypeConfiguration<Certification>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Summary> builder)
    {
        builder.Property(propertyExpression: summary => summary.Text)
                .HasColumnName(name: "summary_text")
                .HasConversion<FormattedTextConverter>();
        builder.Property(propertyExpression: summary => summary.Label)
                .HasColumnName(name: "summary_label")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
    }

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Education> builder)
    {
        builder.Property(propertyExpression: education => education.Qualification)
                .HasColumnName(name: "education_qualification")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
        builder.Property(propertyExpression: education => education.Institution)
                .HasColumnName(name: "education_institution")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
        builder.Property(propertyExpression: education => education.Location)
                .HasColumnName(name: "education_location")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
        builder.Property(propertyExpression: education => education.Start)
                .HasColumnName(name: "education_start")
                .HasConversion<PartialDateConverter>()
                .HasMaxLength(maxLength: PartialDateConverter.MaxLength);
        builder.Property(propertyExpression: education => education.End)
                .HasColumnName(name: "education_end")
                .HasConversion<PartialDateConverter>()
                .HasMaxLength(maxLength: PartialDateConverter.MaxLength);
        builder.Property(propertyExpression: education => education.Text)
                .HasColumnName(name: "education_text")
                .HasConversion<FormattedTextConverter>();
    }

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SpokenLanguage> builder)
    {
        builder.Property(propertyExpression: language => language.Name)
                .HasColumnName(name: "spoken_language_name")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
        builder.Property(propertyExpression: language => language.Level).HasColumnName(name: "spoken_language_level");
    }

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.Property(propertyExpression: project => project.Name)
                .HasColumnName(name: "project_name")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
        builder.Property(propertyExpression: project => project.Link)
                .HasColumnName(name: "project_link")
                .HasMaxLength(maxLength: LinkAddress.MaxLength);
        builder.Property(propertyExpression: project => project.Start)
                .HasColumnName(name: "project_start")
                .HasConversion<PartialDateConverter>()
                .HasMaxLength(maxLength: PartialDateConverter.MaxLength);
        builder.Property(propertyExpression: project => project.End)
                .HasColumnName(name: "project_end")
                .HasConversion<PartialDateConverter>()
                .HasMaxLength(maxLength: PartialDateConverter.MaxLength);
        builder.Property(propertyExpression: project => project.Text)
                .HasColumnName(name: "project_text")
                .HasConversion<FormattedTextConverter>();
    }

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Certification> builder)
    {
        builder.Property(propertyExpression: certification => certification.Name)
                .HasColumnName(name: "certification_name")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
        builder.Property(propertyExpression: certification => certification.Issuer)
                .HasColumnName(name: "certification_issuer")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
        builder.Property(propertyExpression: certification => certification.Issued)
                .HasColumnName(name: "certification_issued")
                .HasConversion<PartialDateConverter>()
                .HasMaxLength(maxLength: PartialDateConverter.MaxLength);
        builder.Property(propertyExpression: certification => certification.Expires)
                .HasColumnName(name: "certification_expires")
                .HasConversion<PartialDateConverter>()
                .HasMaxLength(maxLength: PartialDateConverter.MaxLength);
        builder.Property(propertyExpression: certification => certification.Link)
                .HasColumnName(name: "certification_link")
                .HasMaxLength(maxLength: LinkAddress.MaxLength);
    }
}
