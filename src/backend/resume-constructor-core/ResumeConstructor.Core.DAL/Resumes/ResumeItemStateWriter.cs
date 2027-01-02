using System;
using System.Text.Json;
using ResumeConstructor.Core.DAL.ChangeLog;
using ResumeConstructor.Core.Domain.Resumes;

namespace ResumeConstructor.Core.DAL.Resumes;

/// <summary>
/// Writes the state of a <see cref="ResumeItem"/>, which belongs to the scope of its resume. A missing word on the tick
/// and a missing place are written as <c>null</c>. The row is never marked as deleted, so it always has a state.
/// </summary>
internal sealed class ResumeItemStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(ResumeItem);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.ResumeItem;

    /// <inheritdoc />
    public ChangeScope Scope => ChangeScope.Resume;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((ResumeItem)row).Id;
    }

    /// <inheritdoc />
    public Guid ScopeIdOf(object row)
    {
        return ((ResumeItem)row).ResumeId;
    }

    /// <inheritdoc />
    public bool IsDeleted(object row)
    {
        return false;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var item = (ResumeItem)row;
        json.WriteString(propertyName: "resume_id", value: item.ResumeId);
        json.WriteString(propertyName: "item_id", value: item.ItemId);
        if (item.IsShown is bool isShown)
        {
            json.WriteBoolean(propertyName: "is_shown", value: isShown);
        }
        else
        {
            json.WriteNull(propertyName: "is_shown");
        }

        if (item.Position is int position)
        {
            json.WriteNumber(propertyName: "position", value: position);
        }
        else
        {
            json.WriteNull(propertyName: "position");
        }
    }
}
