using System;
using System.Text.Json;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>Writes the state of a <see cref="Profile"/>, which the id of its account names.</summary>
internal sealed class ProfileStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(Profile);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.Profile;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((Profile)row).AccountId;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var profile = (Profile)row;
        json.WriteString(propertyName: "full_name", value: profile.FullName);
        json.WriteString(propertyName: "location", value: profile.Location);
        json.WriteNumber(propertyName: "version", value: profile.Version);
        json.WriteString(propertyName: "language", value: profile.Language);
    }
}
