using System;
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>Makes the values of a summary. A value that is nothing is left out.</summary>
    /// <param name="label">The label, which only the user sees.</param>
    /// <param name="runs">The runs of the text, such as those of <see cref="LibraryCalls.Run"/>.</param>
    /// <returns>The values as a JSON object.</returns>
    internal static JsonObject Summary(string? label, params JsonObject[] runs)
    {
        return ValuesOf(("label", label), ("runs", ListOf(runs: runs)));
    }

    /// <summary>Makes the values of an education entry. A value that is nothing is left out.</summary>
    /// <param name="qualification">The qualification.</param>
    /// <param name="institution">The institution.</param>
    /// <param name="location">The location.</param>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    /// <param name="runs">The runs of the text, such as those of <see cref="LibraryCalls.Run"/>.</param>
    /// <returns>The values as a JSON object.</returns>
    internal static JsonObject Education(
            string? qualification,
            string? institution,
            string? location = null,
            string? start = null,
            string? end = null,
            JsonObject[]? runs = null)
    {
        return ValuesOf(
                ("qualification", qualification),
                ("institution", institution),
                ("location", location),
                ("start", start),
                ("end", end),
                ("runs", ListOf(runs: runs)));
    }

    /// <summary>Makes the values of a project. A value that is nothing is left out.</summary>
    /// <param name="name">The name.</param>
    /// <param name="link">The web address.</param>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    /// <param name="runs">The runs of the text, such as those of <see cref="LibraryCalls.Run"/>.</param>
    /// <returns>The values as a JSON object.</returns>
    internal static JsonObject Project(
            string? name,
            string? link = null,
            string? start = null,
            string? end = null,
            JsonObject[]? runs = null)
    {
        return ValuesOf(
                ("name", name),
                ("link", link),
                ("start", start),
                ("end", end),
                ("runs", ListOf(runs: runs)));
    }

    /// <summary>Makes the values of a certification. A value that is nothing is left out.</summary>
    /// <param name="name">The name.</param>
    /// <param name="issuer">Who gave it.</param>
    /// <param name="issued">When it was given.</param>
    /// <param name="expires">When it ends.</param>
    /// <param name="link">The web address.</param>
    /// <returns>The values as a JSON object.</returns>
    internal static JsonObject Certification(
            string? name,
            string? issuer = null,
            string? issued = null,
            string? expires = null,
            string? link = null)
    {
        return ValuesOf(
                ("name", name),
                ("issuer", issuer),
                ("issued", issued),
                ("expires", expires),
                ("link", link));
    }

    /// <summary>Makes the values of a skill group. A value that is nothing is left out.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The values as a JSON object.</returns>
    internal static JsonObject SkillGroup(string? name)
    {
        return ValuesOf(("name", name));
    }

    /// <summary>Makes the values of a skill. A value that is nothing is left out.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The values as a JSON object.</returns>
    internal static JsonObject Skill(string? name)
    {
        return ValuesOf(("name", name));
    }

    /// <summary>Makes the values of a custom section. A value that is nothing is left out.</summary>
    /// <param name="title">The title.</param>
    /// <returns>The values as a JSON object.</returns>
    internal static JsonObject CustomSection(string? title)
    {
        return ValuesOf(("title", title));
    }

    /// <summary>Makes the values of an item of a custom section. A value that is nothing is left out.</summary>
    /// <param name="title">The title.</param>
    /// <param name="subtitle">The subtitle.</param>
    /// <param name="start">The start.</param>
    /// <param name="end">The end.</param>
    /// <param name="runs">The runs of the text, such as those of <see cref="LibraryCalls.Run"/>.</param>
    /// <returns>The values as a JSON object.</returns>
    internal static JsonObject CustomItem(
            string? title,
            string? subtitle = null,
            string? start = null,
            string? end = null,
            JsonObject[]? runs = null)
    {
        return ValuesOf(
                ("title", title),
                ("subtitle", subtitle),
                ("start", start),
                ("end", end),
                ("runs", ListOf(runs: runs)));
    }

    /// <summary>
    /// Makes the greatest text a formatted text can be: 2,000 signs in 80 runs, of which two have an address of 1,000
    /// signs. Nearly every sign is one of <see cref="WideText"/>. Every second run is bold, so no two are joined.
    /// </summary>
    /// <returns>The runs.</returns>
    internal static JsonObject[] GreatestRuns()
    {
        JsonObject[] runs =
        [
            .. Enumerable.Range(start: 0, count: 80).Select(selector: index => LibraryCalls.Run(
                    text: WideText(length: 25),
                    bold: index % 2 == 1)),
        ];
        runs[0]["link"] = GreatestAddress();
        runs[1]["link"] = GreatestAddress();
        return runs;
    }

    /// <summary>Makes a web address of the greatest length, 1,000 signs, most of them wide ones.</summary>
    /// <returns>The address.</returns>
    internal static string GreatestAddress()
    {
        return "https://example.test/".PadRight(totalWidth: 1000, paddingChar: WideSign);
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

    private static JsonArray? ListOf(JsonObject[]? runs)
    {
        return runs is null ? null : new JsonArray(items: [.. runs]);
    }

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
