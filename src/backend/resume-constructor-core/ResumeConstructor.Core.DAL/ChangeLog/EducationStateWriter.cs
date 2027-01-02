using System;
using System.Text.Json;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>Writes the state of an <see cref="Education"/>. A date is written as its column holds it.</summary>
internal sealed class EducationStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(Education);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.Education;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((Education)row).Id;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var education = (Education)row;
        json.WriteString(propertyName: "education_qualification", value: education.Qualification);
        json.WriteString(propertyName: "education_institution", value: education.Institution);
        json.WriteString(propertyName: "education_location", value: education.Location);
        json.WriteString(propertyName: "education_start", value: education.Start?.ToString());
        json.WriteString(propertyName: "education_end", value: education.End?.ToString());
        StateText.Write(json: json, column: "education_text", text: education.Text);
    }
}
