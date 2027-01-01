using System;
using System.Text.Json;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>
/// Writes the state of a <see cref="Bullet"/>. The text is the list of runs that <see cref="FormattedTextConverter"/>
/// stores, so a text has one written form in the whole database.
/// </summary>
internal sealed class BulletStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(Bullet);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.Bullet;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((Bullet)row).Id;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var bullet = (Bullet)row;
        json.WritePropertyName(propertyName: "bullet_text");
        json.WriteRawValue(json: _converter.ConvertToProviderTyped(bullet.Text));
    }

    private static readonly FormattedTextConverter _converter = new();
}
