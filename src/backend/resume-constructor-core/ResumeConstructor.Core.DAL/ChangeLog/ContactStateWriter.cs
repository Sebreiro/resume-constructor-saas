using System;
using System.Text.Json;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>Writes the state of a <see cref="Contact"/>. The type is written as its stored number.</summary>
internal sealed class ContactStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(Contact);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.Contact;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((Contact)row).Id;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var contact = (Contact)row;
        json.WriteNumber(propertyName: "contact_type", value: (int)contact.Type);
        json.WriteString(propertyName: "contact_value", value: contact.Value);
        json.WriteString(propertyName: "contact_label", value: contact.Label);
    }
}
