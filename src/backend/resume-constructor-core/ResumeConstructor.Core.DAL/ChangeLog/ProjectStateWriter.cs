using System;
using System.Text.Json;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>Writes the state of a <see cref="Project"/>.</summary>
internal sealed class ProjectStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(Project);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.Project;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((Project)row).Id;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var project = (Project)row;
        json.WriteString(propertyName: "project_name", value: project.Name);
        json.WriteString(propertyName: "project_link", value: project.Link);
        json.WriteString(propertyName: "project_start", value: project.Start?.ToString());
        json.WriteString(propertyName: "project_end", value: project.End?.ToString());
        StateText.Write(json: json, column: "project_text", text: project.Text);
    }
}
