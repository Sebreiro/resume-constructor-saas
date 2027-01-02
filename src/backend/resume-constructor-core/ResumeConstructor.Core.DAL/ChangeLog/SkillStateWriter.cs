using System;
using System.Text.Json;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>Writes the state of a <see cref="Skill"/>.</summary>
internal sealed class SkillStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(Skill);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.Skill;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((Skill)row).Id;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var skill = (Skill)row;
        json.WriteString(propertyName: "skill_name", value: skill.Name);
    }
}
