using System.Collections.Generic;
using System.Text.Json.Nodes;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.OpenApi;

/// <summary>
/// Proofs of the search that the contract tests run on the served document. The served document holds no text
/// from a code comment, so these tests run the search on sample documents that do hold such texts: a search that
/// found nothing in them would let a comment into the published contract unseen.
/// </summary>
public sealed class DocumentTextTests
{
    /// <summary>
    /// Under <c>paths</c> the search lists every summary and description: on a path, an operation, a parameter,
    /// a request body and a header, and inside a schema that is written in place and not as a reference. It
    /// leaves out the description that OpenAPI requires of each answer, and a property that is named
    /// <c>description</c>.
    /// </summary>
    [Fact]
    public void FindUnderPaths_SampleWithTexts_ListsEveryTextButTheAnswerDescription()
    {
        JsonObject paths = Parse(json: PathsWithTexts);

        List<string> found = DocumentText.FindUnderPaths(paths: paths);

        found.ShouldBe(expected:
        [
            "#/paths/~1api~1things~1{id}/summary",
            "#/paths/~1api~1things~1{id}/get/description",
            "#/paths/~1api~1things~1{id}/get/parameters/0/description",
            "#/paths/~1api~1things~1{id}/get/parameters/0/schema/description",
            "#/paths/~1api~1things~1{id}/get/requestBody/description",
            "#/paths/~1api~1things~1{id}/get/requestBody/content/application~1json/schema/properties/name/description",
            "#/paths/~1api~1things~1{id}/get/responses/200/headers/ETag/description",
            "#/paths/~1api~1things~1{id}/get/responses/200/content/application~1json/schema/description",
        ]);
    }

    /// <summary>
    /// Outside <c>paths</c> no description is left out: under the schemas a member named <c>responses</c> has no
    /// meaning, so a description below it is listed like any other, and so is a summary. A property that is
    /// named <c>description</c> is not a text.
    /// </summary>
    [Fact]
    public void Find_SchemasWithTexts_ListsEveryText()
    {
        JsonObject schemas = Parse(json: SchemasWithTexts);

        List<string> found = DocumentText.Find(node: schemas, pointer: "#/components/schemas");

        found.ShouldBe(expected:
        [
            "#/components/schemas/Thing/description",
            "#/components/schemas/Thing/properties/name/summary",
            "#/components/schemas/Thing/properties/kind/oneOf/1/description",
            "#/components/schemas/Thing/responses/200/description",
        ]);
    }

    private const string PathsWithTexts =
            """
            {
              "/api/things/{id}": {
                "summary": "a text on the path",
                "get": {
                  "description": "a text on the operation",
                  "parameters": [
                    {
                      "name": "id",
                      "in": "path",
                      "description": "a text on the parameter",
                      "schema": { "type": "string", "description": "a text in the schema of the parameter" }
                    }
                  ],
                  "requestBody": {
                    "description": "a text on the request body",
                    "content": {
                      "application/json": {
                        "schema": {
                          "type": "object",
                          "properties": {
                            "description": { "type": "string" },
                            "name": { "type": "string", "description": "a text on a property" }
                          }
                        }
                      }
                    }
                  },
                  "responses": {
                    "200": {
                      "description": "OK",
                      "headers": {
                        "ETag": { "description": "a text on the header", "schema": { "type": "string" } }
                      },
                      "content": {
                        "application/json": {
                          "schema": { "type": "object", "description": "a text in the schema of the answer" }
                        }
                      }
                    }
                  }
                }
              }
            }
            """;

    private const string SchemasWithTexts =
            """
            {
              "Thing": {
                "type": "object",
                "description": "a text on the schema",
                "properties": {
                  "description": { "type": "string" },
                  "name": { "type": "string", "summary": "a summary on a property" },
                  "kind": { "oneOf": [ { "type": "null" }, { "type": "string", "description": "a text in a list" } ] }
                },
                "responses": { "200": { "description": "a text below a member named responses" } }
              }
            }
            """;

    private static JsonObject Parse(string json)
    {
        var node = JsonNode.Parse(json: json);
        node.ShouldNotBeNull();
        return node.AsObject();
    }
}
