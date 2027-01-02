using System;
using System.Text.Json;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>Writes the state of a <see cref="CustomSection"/>. Its items have states of their own.</summary>
internal sealed class CustomSectionStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(CustomSection);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.CustomSection;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((CustomSection)row).Id;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var section = (CustomSection)row;
        json.WriteString(propertyName: "custom_section_title", value: section.Title);
    }
}
