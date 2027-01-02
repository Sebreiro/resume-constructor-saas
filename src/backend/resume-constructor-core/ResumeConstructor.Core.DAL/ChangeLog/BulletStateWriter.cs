using System;
using System.Text.Json;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>Writes the state of a <see cref="Bullet"/>.</summary>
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
        StateText.Write(json: json, column: "bullet_text", text: bullet.Text);
    }
}
