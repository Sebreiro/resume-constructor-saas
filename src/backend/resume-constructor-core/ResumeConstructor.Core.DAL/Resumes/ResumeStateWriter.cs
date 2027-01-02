using System;
using System.Text.Json;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.Domain.Resumes;

namespace ResumeConstructor.Core.DAL.Resumes;

/// <summary>Writes the state of a <see cref="Resume"/>, which is its own scope and can be marked as deleted.</summary>
internal sealed class ResumeStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(Resume);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.Resume;

    /// <inheritdoc />
    public ChangeScope Scope => ChangeScope.Resume;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((Resume)row).Id;
    }

    /// <inheritdoc />
    public Guid ScopeIdOf(object row)
    {
        return ((Resume)row).Id;
    }

    /// <inheritdoc />
    public bool IsDeleted(object row)
    {
        return ((Resume)row).DeletedAt is not null;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var resume = (Resume)row;
        json.WriteString(propertyName: "name", value: resume.Name);
        json.WriteNumber(propertyName: "version", value: resume.Version);
        json.WriteString(propertyName: "created_at", value: resume.CreatedAt.ToUniversalTime());
    }
}
