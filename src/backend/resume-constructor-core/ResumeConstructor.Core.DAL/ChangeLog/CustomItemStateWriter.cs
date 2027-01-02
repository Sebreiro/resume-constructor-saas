using System;
using System.Text.Json;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>Writes the state of a <see cref="CustomItem"/>.</summary>
internal sealed class CustomItemStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(CustomItem);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.CustomItem;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((CustomItem)row).Id;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var item = (CustomItem)row;
        json.WriteString(propertyName: "custom_item_title", value: item.Title);
        json.WriteString(propertyName: "custom_item_subtitle", value: item.Subtitle);
        json.WriteString(propertyName: "custom_item_start", value: item.Start?.ToString());
        json.WriteString(propertyName: "custom_item_end", value: item.End?.ToString());
        StateText.Write(json: json, column: "custom_item_text", text: item.Text);
    }
}
