using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.Library;

/// <summary>
/// Maps the fields of the kinds that stand directly in the library and have nothing under them. Each field has a column
/// of its own in the table <c>library_item</c>, as <see cref="LibraryKindMapping"/> says, which maps the contacts, the
/// jobs and what stands under a job.
/// </summary>
internal sealed class FlatKindMapping : IEntityTypeConfiguration<SpokenLanguage>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SpokenLanguage> builder)
    {
        builder.Property(propertyExpression: language => language.Name)
                .HasColumnName(name: "spoken_language_name")
                .HasMaxLength(maxLength: LibraryLimits.MaxNameLength);
        builder.Property(propertyExpression: language => language.Level).HasColumnName(name: "spoken_language_level");
    }
}
