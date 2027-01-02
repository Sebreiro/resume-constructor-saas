using System;
using System.Collections.Generic;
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
        return Find(document: document, schema: schema as JsonObject, value: body, place: "body");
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
        return
        [
            .. Find(document: document, operation: operation, body: body)
                    .Where(predicate: id => !named.Any(predicate: known => string.Equals(
                            a: id.Text,
                            b: known.ToString(),
                            comparisonType: StringComparison.OrdinalIgnoreCase)))
                    .Select(selector: id => id.Place),
        ];
    }

    /// <summary>The keywords under which a schema holds other schemas for the same value.</summary>
    private static readonly string[] _sameValue = ["allOf", "anyOf", "oneOf"];

    private static IReadOnlyList<(string Place, string? Text)> Find(
            JsonObject document,
            JsonObject? schema,
            JsonNode? value,
            string place)
    {
        if (schema is null)
        {
            return [];
        }

        if (schema["$ref"]?.GetValue<string>() is string reference)
        {
            string name = reference.Split(separator: '/')[^1];
            JsonObject named = (document["components"]?["schemas"]?[name]).ShouldNotBeNull().AsObject();
            return Find(document: document, schema: named, value: value, place: place);
        }

        if (string.Equals(a: schema["format"]?.ToString(), b: "uuid", comparisonType: StringComparison.Ordinal))
        {
            return [(place, value?.ToString())];
        }

        return
        [
            .. PartsOf(schema: schema, value: value, place: place).SelectMany(selector: part => Find(
                    document: document,
                    schema: part.Schema as JsonObject,
                    value: part.Value,
                    place: part.Place)),
        ];
    }

    /// <summary>
    /// Gives the schemas inside a schema, each with its part of the value: the members of an object, the elements of a
    /// list, and the schemas that stand for the value itself. A list without an element gives one without a value.
    /// </summary>
    private static IEnumerable<(JsonNode? Schema, JsonNode? Value, string Place)> PartsOf(
            JsonObject schema,
            JsonNode? value,
            string place)
    {
        IEnumerable<KeyValuePair<string, JsonNode?>> members = schema["properties"] as JsonObject ?? [];
        IEnumerable<JsonNode?> elements = value is JsonArray { Count: > 0 } list ? list : [null];
        return
        [
            .. members.Select(selector: member =>
                    (member.Value, (value as JsonObject)?[member.Key], $"{place}.{member.Key}")),
            .. elements.Select(selector: element => (schema["items"], element, $"{place}[]")),
            .. _sameValue.SelectMany(selector: keyword => schema[keyword] as JsonArray ?? [])
                    .Select(selector: part => (part, value, place)),
        ];
    }
}
