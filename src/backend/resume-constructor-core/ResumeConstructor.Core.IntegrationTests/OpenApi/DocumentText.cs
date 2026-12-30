using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.WebUtilities;

namespace ResumeConstructor.Core.IntegrationTests.OpenApi;

/// <summary>
/// The search for the texts of an OpenAPI document that a code comment could reach: a summary or a description.
/// The contract tests run it on the served document. Each text is named by the JSON pointer of its place.
/// </summary>
internal static class DocumentText
{
    /// <summary>
    /// Lists every summary and description below a node. A member of <c>properties</c> is the name of a property
    /// and not a keyword, so a property that is named <c>description</c> is not a text.
    /// </summary>
    /// <param name="node">The node to search, such as the schemas of the document.</param>
    /// <param name="pointer">The JSON pointer of the node.</param>
    /// <returns>The JSON pointer of every text, in the order of the document.</returns>
    internal static List<string> Find(JsonNode? node, string pointer)
    {
        List<string> found = [];
        Collect(node: node, pointer: pointer, kind: NodeKind.Keywords, hasAnswers: false, found: found);
        return found;
    }

    /// <summary>
    /// Lists every summary and description under <c>paths</c>, at any depth: on a path, an operation, a
    /// parameter, a request body or a header, and inside a schema that is written in place and not as a
    /// reference. The description that OpenAPI requires of each answer is the one text left out;
    /// <see cref="AnswersWithOtherText"/> checks it.
    /// </summary>
    /// <param name="paths">The <c>paths</c> member of the document.</param>
    /// <returns>The JSON pointer of every text, in the order of the document.</returns>
    internal static List<string> FindUnderPaths(JsonObject paths)
    {
        List<string> found = [];
        Collect(node: paths, pointer: "#/paths", kind: NodeKind.Names, hasAnswers: true, found: found);
        return found;
    }

    /// <summary>Lists the operations of a path: its members that answer.</summary>
    /// <param name="pathItem">A member of <c>paths</c>.</param>
    /// <returns>The operations of the path.</returns>
    internal static IEnumerable<JsonObject> Operations(JsonNode? pathItem)
    {
        return pathItem is JsonObject members
                ? members.Select(selector: member => member.Value)
                        .OfType<JsonObject>()
                        .Where(predicate: member => member.ContainsKey(propertyName: "responses"))
                : [];
    }

    /// <summary>
    /// Lists the answers of an operation whose description is not the standard reason phrase of their status
    /// code. OpenAPI requires a description of every answer, so it is the one text an operation holds.
    /// </summary>
    /// <param name="operation">An operation of the document.</param>
    /// <returns>The status code and the description of every such answer.</returns>
    /// <exception cref="InvalidOperationException">The operation has no object of answers.</exception>
    internal static IEnumerable<string> AnswersWithOtherText(JsonObject operation)
    {
        JsonObject answers = operation["responses"] as JsonObject
                ?? throw new InvalidOperationException(message: "The operation has no object of answers.");
        return answers
                .Select(selector: answer => new
                {
                    StatusCode = answer.Key,
                    Text = answer.Value?["description"]?.GetValue<string>(),
                })
                .Where(predicate: answer => !IsReasonPhrase(statusCode: answer.StatusCode, text: answer.Text))
                .Select(selector: answer => $"{answer.StatusCode}: {answer.Text}");
    }

    private static void Collect(JsonNode? node, string pointer, NodeKind kind, bool hasAnswers, List<string> found)
    {
        if (node is JsonArray array)
        {
            for (int index = 0; index < array.Count; index++)
            {
                Collect(
                        node: array[index],
                        pointer: $"{pointer}/{index}",
                        kind: NodeKind.Keywords,
                        hasAnswers: hasAnswers,
                        found: found);
            }

            return;
        }

        if (node is not JsonObject members)
        {
            return;
        }

        foreach (KeyValuePair<string, JsonNode?> member in members)
        {
            string place = $"{pointer}/{Escape(name: member.Key)}";
            if (IsText(kind: kind, name: member.Key))
            {
                found.Add(item: place);
            }

            Collect(
                    node: member.Value,
                    pointer: place,
                    kind: KindOfMember(kind: kind, name: member.Key, hasAnswers: hasAnswers),
                    hasAnswers: hasAnswers,
                    found: found);
        }
    }

    private static bool IsText(NodeKind kind, string name)
    {
        return kind switch
        {
            NodeKind.Keywords => IsKeyword(name: name, keyword: "summary")
                    || IsKeyword(name: name, keyword: "description"),
            NodeKind.Answer => IsKeyword(name: name, keyword: "summary"),
            _ => false,
        };
    }

    private static NodeKind KindOfMember(NodeKind kind, string name, bool hasAnswers)
    {
        if (kind == NodeKind.Names)
        {
            return NodeKind.Keywords;
        }

        if (kind == NodeKind.Answers)
        {
            return NodeKind.Answer;
        }

        if (IsKeyword(name: name, keyword: "properties"))
        {
            return NodeKind.Names;
        }

        return hasAnswers && IsKeyword(name: name, keyword: "responses") ? NodeKind.Answers : NodeKind.Keywords;
    }

    private static bool IsReasonPhrase(string statusCode, string? text)
    {
        bool isNumber = int.TryParse(
                s: statusCode,
                style: NumberStyles.None,
                provider: CultureInfo.InvariantCulture,
                result: out int code);
        return isNumber && string.Equals(
                a: text,
                b: ReasonPhrases.GetReasonPhrase(statusCode: code),
                comparisonType: StringComparison.Ordinal);
    }

    private static bool IsKeyword(string name, string keyword)
    {
        return string.Equals(a: name, b: keyword, comparisonType: StringComparison.Ordinal);
    }

    private static string Escape(string name)
    {
        return name.Replace(oldValue: "~", newValue: "~0", comparisonType: StringComparison.Ordinal)
                .Replace(oldValue: "/", newValue: "~1", comparisonType: StringComparison.Ordinal);
    }

    /// <summary>What the members of a JSON object are, which decides whether a member can be a text.</summary>
    private enum NodeKind
    {
        /// <summary>The members are keywords of OpenAPI, so a summary or a description is a text.</summary>
        Keywords = 0,

        /// <summary>The members are names, such as the paths or the properties of a schema: none is a text.</summary>
        Names = 1,

        /// <summary>The members are the answers of an operation, by status code: none is a text.</summary>
        Answers = 2,

        /// <summary>The members are the keywords of one answer, whose description OpenAPI requires.</summary>
        Answer = 3,
    }
}
