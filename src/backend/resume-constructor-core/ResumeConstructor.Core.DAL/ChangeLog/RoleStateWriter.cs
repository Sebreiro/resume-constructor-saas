using System;
using System.Text.Json;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>Writes the state of a <see cref="Role"/>. Its bullets have states of their own.</summary>
internal sealed class RoleStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(Role);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.Role;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((Role)row).Id;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var role = (Role)row;
        json.WriteString(propertyName: "role_title", value: role.Title);
        json.WriteString(propertyName: "role_start", value: role.Start.ToString());
        json.WriteString(propertyName: "role_end", value: role.End?.ToString());
        json.WriteString(propertyName: "role_location", value: role.Location);
    }
}
