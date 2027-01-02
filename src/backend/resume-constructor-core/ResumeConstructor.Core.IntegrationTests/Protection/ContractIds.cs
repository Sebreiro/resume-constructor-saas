using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Protection;

/// <summary>
/// The ids that the published document names in the body of a route: every member of the format <c>uuid</c>, also in a
/// list, in an object inside the body, and where the contract does not require it.
/// </summary>
internal static class ContractIds
{
    /// <summary>Reads the document that a host publishes.</summary>
    /// <param name="factory">The host under test, in the Development environment.</param>
    /// <returns>A task whose result is the document.</returns>
    internal static async Task<JsonObject> ReadDocumentAsync(WebApplicationFactory<Program> factory)
    {
        using HttpClient client = factory.CreateClient();
        string document = await client.GetStringAsync(
                requestUri: "/openapi/v1.json",
                cancellationToken: TestContext.Current.CancellationToken);
        return JsonNode.Parse(json: document).ShouldNotBeNull().AsObject();
    }

    /// <summary>Finds the ids of an operation in a body.</summary>
    /// <param name="document">The published document.</param>
    /// <param name="operation">The operation of the document.</param>
    /// <param name="body">The body of a call, or nothing.</param>
    /// <returns>
    /// Each id by its place, such as <c>body.ids[]</c>, with the text that the body holds there; no text when the body
    /// lacks the member.
    /// </returns>
    internal static IReadOnlyList<(string Place, string? Text)> Find(
            JsonObject document,
            JsonObject operation,
            JsonNode? body)
    {
        JsonNode? schema = operation["requestBody"]?["content"]?["application/json"]?["schema"];
        return
        [
            .. Find(document: document, schema: schema as JsonObject, value: body, at: new Spot(place: "body"))
                    .Select(selector: id => (id.At.Place, id.Text)),
        ];
    }

    /// <summary>
    /// Finds the ids of an operation that a body lacks or holds with a text that is none of the named ids. An id that
    /// the contract does not require of the elements of a list counts as there when one element of that list carries
    /// it: an element then names something else in its place. Each list is judged by itself. So these are still found:
    /// a list in which no element carries the id, an empty list, an id that the contract requires and one element
    /// lacks, and every id that is missing outside a list.
    /// </summary>
    /// <param name="document">The published document.</param>
    /// <param name="operation">The operation of the document.</param>
    /// <param name="body">The body of a call, or nothing.</param>
    /// <param name="named">The ids that the call may carry.</param>
    /// <returns>The place of each such id, such as <c>body.ids[]</c>.</returns>
    internal static IReadOnlyList<string> FindUnnamed(
            JsonObject document,
            JsonObject operation,
            JsonNode? body,
            IEnumerable<Guid> named)
    {
        JsonNode? schema = operation["requestBody"]?["content"]?["application/json"]?["schema"];
        IReadOnlyList<(Spot At, string? Text)> found = Find(
                document: document,
                schema: schema as JsonObject,
                value: body,
                at: new Spot(place: "body"));
        HashSet<(string? List, string Place)> carried =
        [
            .. found.Where(predicate: id => id.Text is not null).Select(selector: id => (id.At.List, id.At.Place)),
        ];
        var texts = named.Select(selector: id => id.ToString()).ToHashSet(comparer: StringComparer.OrdinalIgnoreCase);
        return
        [
            .. found.Where(predicate: id => id.Text is null
                    ? !id.At.MayBeLeftOut || !carried.Contains(item: (id.At.List, id.At.Place))
                    : !texts.Contains(item: id.Text)).Select(selector: id => id.At.Place),
        ];
    }

    /// <summary>The keywords under which a schema holds other schemas for the same value.</summary>
    private static readonly string[] _sameValue = ["allOf", "anyOf", "oneOf"];

    private static IReadOnlyList<(Spot At, string? Text)> Find(
            JsonObject document,
            JsonObject? schema,
            JsonNode? value,
            Spot at)
    {
        if (schema is null)
        {
            return [];
        }

        if (schema["$ref"]?.GetValue<string>() is string reference)
        {
            string name = reference.Split(separator: '/')[^1];
            JsonObject named = (document["components"]?["schemas"]?[name]).ShouldNotBeNull().AsObject();
            return Find(document: document, schema: named, value: value, at: at);
        }

        if (string.Equals(a: schema["format"]?.ToString(), b: "uuid", comparisonType: StringComparison.Ordinal))
        {
            return [(at, value?.ToString())];
        }

        return
        [
            .. PartsOf(schema: schema, value: value, at: at).SelectMany(selector: part => Find(
                    document: document,
                    schema: part.Schema as JsonObject,
                    value: part.Value,
                    at: part.At)),
        ];
    }

    /// <summary>
    /// Gives the schemas inside a schema, each with its part of the value: the members of an object, the elements of a
    /// list, and the schemas that stand for the value itself. A list without an element gives one without a value.
    /// </summary>
    private static IEnumerable<(JsonNode? Schema, JsonNode? Value, Spot At)> PartsOf(
            JsonObject schema,
            JsonNode? value,
            Spot at)
    {
        var required = (schema["required"] as JsonArray ?? [])
                .Select(selector: name => name?.ToString())
                .ToHashSet(comparer: StringComparer.Ordinal);
        IEnumerable<KeyValuePair<string, JsonNode?>> members = schema["properties"] as JsonObject ?? [];
        IEnumerable<JsonNode?> elements = value is JsonArray { Count: > 0 } list ? list : [null];
        return
        [
            .. members.Select(selector: member => (
                    member.Value,
                    (value as JsonObject)?[member.Key],
                    at.Member(name: member.Key, isRequired: required.Contains(item: member.Key)))),
            .. elements.Select(selector: (element, index) => (schema["items"], element, at.Element(index: index))),
            .. _sameValue.SelectMany(selector: keyword => schema[keyword] as JsonArray ?? [])
                    .Select(selector: part => (part, value, at)),
        ];
    }

    /// <summary>A place in a body: what a failure calls it, the list around it, and whether it may be empty.</summary>
    private sealed class Spot
    {
        /// <summary>Initializes a new instance of the <see cref="Spot"/> class for the body itself.</summary>
        /// <param name="place">What a failure calls the place.</param>
        internal Spot(string place)
                : this(place: place, path: place, list: null, mayBeLeftOut: false)
        {
        }

        /// <summary>Gets what a failure calls the place. Every element of a list has the same name.</summary>
        internal string Place { get; }

        /// <summary>Gets the path of the nearest list around the place, which is another one for every list.</summary>
        internal string? List { get; }

        /// <summary>Gets whether the contract lets an element of that list leave the place out.</summary>
        internal bool MayBeLeftOut { get; }

        /// <summary>Gives the place of a member of the object that stands here.</summary>
        /// <param name="name">The name of the member.</param>
        /// <param name="isRequired">Whether the contract requires the member.</param>
        /// <returns>The place.</returns>
        internal Spot Member(string name, bool isRequired)
        {
            return new Spot(
                    place: $"{Place}.{name}",
                    path: $"{_path}.{name}",
                    list: List,
                    mayBeLeftOut: List is not null && (MayBeLeftOut || !isRequired));
        }

        /// <summary>Gives the place of an element of the list that stands here.</summary>
        /// <param name="index">The index of the element.</param>
        /// <returns>The place.</returns>
        internal Spot Element(int index)
        {
            return new Spot(
                    place: $"{Place}[]",
                    path: string.Create(provider: CultureInfo.InvariantCulture, handler: $"{_path}[{index}]"),
                    list: _path,
                    mayBeLeftOut: false);
        }

        private readonly string _path;

        private Spot(string place, string path, string? list, bool mayBeLeftOut)
        {
            Place = place;
            List = list;
            MayBeLeftOut = mayBeLeftOut;
            _path = path;
        }
    }
}
