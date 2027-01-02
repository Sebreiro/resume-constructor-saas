using System.Text.Json;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.Domain.Text;

namespace ResumeConstructor.Core.DAL.ChangeLog;

/// <summary>
/// Writes a formatted text into the state of an item. It is the list of runs that <see cref="FormattedTextConverter"/>
/// stores, so a text has one written form in the whole database.
/// </summary>
internal static class StateText
{
    /// <summary>Writes a text, or <c>null</c> for one that is missing, as its column holds it.</summary>
    /// <param name="json">The writer, inside the object of the state.</param>
    /// <param name="column">The name of the column of the text.</param>
    /// <param name="text">The text, or nothing.</param>
    internal static void Write(Utf8JsonWriter json, string column, FormattedText? text)
    {
        json.WritePropertyName(propertyName: column);
        if (text is null)
        {
            json.WriteNullValue();
            return;
        }

        json.WriteRawValue(json: _converter.ConvertToProviderTyped(text));
    }

    private static readonly FormattedTextConverter _converter = new();
}
