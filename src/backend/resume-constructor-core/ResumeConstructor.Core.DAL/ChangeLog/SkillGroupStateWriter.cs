using System;
using System.Text.Json;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>Writes the state of a <see cref="SkillGroup"/>. Its skills have states of their own.</summary>
internal sealed class SkillGroupStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(SkillGroup);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.SkillGroup;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((SkillGroup)row).Id;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var group = (SkillGroup)row;
        json.WriteString(propertyName: "skill_group_name", value: group.Name);
    }
}
