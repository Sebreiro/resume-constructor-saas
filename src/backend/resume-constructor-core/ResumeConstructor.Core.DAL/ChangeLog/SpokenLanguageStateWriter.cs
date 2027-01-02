using System;
using System.Text.Json;
using ResumeConstructor.Core.Domain.Library;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>Writes the state of a <see cref="SpokenLanguage"/>. The level is written as its stored number.</summary>
internal sealed class SpokenLanguageStateWriter : IStateWriter
{
    /// <inheritdoc />
    public Type RowType => typeof(SpokenLanguage);

    /// <inheritdoc />
    public ChangedItemKind Kind => ChangedItemKind.SpokenLanguage;

    /// <inheritdoc />
    public Guid IdOf(object row)
    {
        return ((SpokenLanguage)row).Id;
    }

    /// <inheritdoc />
    public void WriteFields(Utf8JsonWriter json, object row)
    {
        var language = (SpokenLanguage)row;
        json.WriteString(propertyName: "spoken_language_name", value: language.Name);
        json.WriteNumber(propertyName: "spoken_language_level", value: (int)language.Level);
    }
}
