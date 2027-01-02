using System;
using System.Text.Json;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>Writes the state of a <see cref="Summary"/>.</summary>
internal sealed class SummaryStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(Summary);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.Summary;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((Summary)row).Id;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var summary = (Summary)row;
        StateText.Write(json: json, column: "summary_text", text: summary.Text);
        json.WriteString(propertyName: "summary_label", value: summary.Label);
    }
}
