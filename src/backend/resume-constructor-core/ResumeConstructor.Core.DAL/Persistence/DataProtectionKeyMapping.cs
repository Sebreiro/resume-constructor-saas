using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// Maps the key entity of ASP.NET Core Data Protection to the table <c>data_protection_key</c>, with the table,
/// the columns and the key named in snake_case. A row is one key of the key ring, as the XML text that Data
/// Protection writes. The entity is the type of the Data Protection package, so it does not follow the entity
/// rule of the product.
/// </summary>
internal sealed class DataProtectionKeyMapping : IEntityTypeConfiguration<DataProtectionKey>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<DataProtectionKey> builder)
    {
        builder.ToTable(name: "data_protection_key");
        builder.HasKey(keyExpression: key => key.Id).HasName(name: "pk_data_protection_key");
        builder.Property(propertyExpression: key => key.Id).HasColumnName(name: "id");
        builder.Property(propertyExpression: key => key.FriendlyName).HasColumnName(name: "friendly_name");
        builder.Property(propertyExpression: key => key.Xml).HasColumnName(name: "xml");
    }
}
