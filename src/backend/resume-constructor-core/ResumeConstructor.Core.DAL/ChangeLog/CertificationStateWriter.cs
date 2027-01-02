using System;
using System.Text.Json;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>Writes the state of a <see cref="Certification"/>.</summary>
internal sealed class CertificationStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(Certification);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.Certification;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((Certification)row).Id;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var certification = (Certification)row;
        json.WriteString(propertyName: "certification_name", value: certification.Name);
        json.WriteString(propertyName: "certification_issuer", value: certification.Issuer);
        json.WriteString(propertyName: "certification_issued", value: certification.Issued?.ToString());
        json.WriteString(propertyName: "certification_expires", value: certification.Expires?.ToString());
        json.WriteString(propertyName: "certification_link", value: certification.Link);
    }
}
