using System;
using System.Text.Json;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>Writes the state of a <see cref="Job"/>. Its roles have states of their own.</summary>
internal sealed class JobStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(Job);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.Job;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((Job)row).Id;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var job = (Job)row;
        json.WriteString(propertyName: "company", value: job.Company);
        json.WriteString(propertyName: "job_description", value: job.Description);
    }
}
