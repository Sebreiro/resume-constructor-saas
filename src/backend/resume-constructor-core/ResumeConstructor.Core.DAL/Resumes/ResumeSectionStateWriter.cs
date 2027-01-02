using System;
using System.Text.Json;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.Domain.Resumes;

namespace ResumeConstructor.Core.DAL.Resumes;

/// <summary>
/// Writes the state of a <see cref="ResumeSection"/>, which belongs to the scope of its resume: the number of the
/// section, and its place or <c>null</c>. The row is never marked as deleted, so it always has a state.
/// </summary>
internal sealed class ResumeSectionStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(ResumeSection);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.ResumeSection;

    /// <inheritdoc />
    public ChangeScope Scope => ChangeScope.Resume;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((ResumeSection)row).Id;
    }

    /// <inheritdoc />
    public Guid ScopeIdOf(object row)
    {
        return ((ResumeSection)row).ResumeId;
    }

    /// <inheritdoc />
    public bool IsDeleted(object row)
    {
        return false;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var section = (ResumeSection)row;
        json.WriteString(propertyName: "resume_id", value: section.ResumeId);
        json.WriteNumber(propertyName: "section", value: (int)section.Section);
        if (section.Position is int position)
        {
            json.WriteNumber(propertyName: "position", value: position);
        }
        else
        {
            json.WriteNull(propertyName: "position");
        }
    }
}
