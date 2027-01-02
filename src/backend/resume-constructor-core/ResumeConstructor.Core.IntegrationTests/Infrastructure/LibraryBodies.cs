using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The bodies of the library routes for the kinds beside contacts, jobs, roles and bullets. A body is made of two
/// parts: the values of an item, and what the add or the edit sends beside them.
/// </summary>
internal static class LibraryBodies
{
    /// <summary>Makes the body that adds an item to a list of the library itself.</summary>
    /// <param name="libraryId">The id of the library.</param>
    /// <param name="values">The values of the item. The id is added to them.</param>
    /// <returns>The body.</returns>
    internal static JsonObject Add(Guid libraryId, JsonObject values)
    {
        values["libraryId"] = libraryId;
        return values;
    }

    /// <summary>Makes the body that edits an item.</summary>
    /// <param name="version">The version the user saw.</param>
    /// <param name="values">The values of the item. The version is added to them.</param>
    /// <returns>The body.</returns>
    internal static JsonObject Edit(int version, JsonObject values)
    {
        values["version"] = version;
        return values;
    }

    /// <summary>Makes the values of a spoken language. A value that is nothing is left out.</summary>
    /// <param name="name">The name of the language.</param>
    /// <param name="level">The level by its name in the contract.</param>
    /// <returns>The values as a JSON object.</returns>
    internal static JsonObject SpokenLanguage(string? name, string? level)
    {
        return ValuesOf(("name", name), ("level", level));
    }

    /// <summary>
    /// Makes a text of signs that take three bytes each, which is the most that one sign of a text can take.
    /// </summary>
    /// <param name="length">The number of signs.</param>
    /// <returns>The text.</returns>
    internal static string WideText(int length)
    {
        return new string(c: WideSign, count: length);
    }

    private const char WideSign = '\u8A9E';

    private static JsonObject ValuesOf(params IReadOnlyList<(string Name, JsonNode? Value)> members)
    {
        JsonObject values = [];
        foreach ((string name, JsonNode? value) in members)
        {
            if (value is not null)
            {
                values.Add(propertyName: name, value: value);
            }
        }

        return values;
    }
}
