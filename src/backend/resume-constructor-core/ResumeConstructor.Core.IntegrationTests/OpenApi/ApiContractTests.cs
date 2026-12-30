using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Hosting;
using ResumeConstructor.Core.API;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.OpenApi;

/// <summary>
/// Proofs of the published HTTP contract on the real host: where the OpenAPI document is served, and the shape a
/// client generator reads from it. The document is read as JSON values, the way a generator reads it.
/// </summary>
public sealed class ApiContractTests
{
    /// <summary>In Development the document address answers 200 with an OpenAPI 3.1 document.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_Returns200WithVersion31()
    {
        JsonObject document = await GetDocumentAsync();

        string? version = document["openapi"]?.GetValue<string>();
        version.ShouldNotBeNull();
        version.ShouldStartWith(expected: "3.1.");
    }

    /// <summary>Outside Development the document address answers 404, so the contract is not published.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Production_Returns404()
    {
        await using var factory = new ResumeApiFactory(environment: Environments.Production);
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(
                requestUri: DocumentPath,
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Every published path sits under <c>/api/</c>, is written in lower-case kebab-case and has no version
    /// segment; a segment in braces is a route parameter. The status route is published and the monitoring route
    /// is not.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_PublishesOnlyKebabCaseApiPaths()
    {
        JsonObject document = await GetDocumentAsync();

        string[] paths = [.. Descend(root: document, names: ["paths"]).Select(selector: path => path.Key)];

        paths.ShouldContain(expected: ApiRoutes.ServiceStatus, comparer: StringComparer.Ordinal);
        paths.ShouldNotContain(expected: ApiRoutes.Health, comparer: StringComparer.Ordinal);
        paths.Where(predicate: path => !IsProductPath(path: path)).ShouldBeEmpty();
    }

    /// <summary>
    /// The document names no server, so it is the same on every machine, and its title is the fixed one.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_HasNoServersAndTheFixedTitle()
    {
        JsonObject document = await GetDocumentAsync();

        document["servers"].ShouldBeNull();
        Descend(root: document, names: ["info"])["title"]?.GetValue<string>().ShouldBe(expected: DocumentTitle);
    }

    /// <summary>
    /// The readiness enum is the strings <c>Ready</c> and <c>NotReady</c>, and no enum of the document offers
    /// <c>Unknown</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_NeverOffersUnknown()
    {
        JsonObject document = await GetDocumentAsync();

        JsonObject readiness = Descend(root: document, names: ["components", "schemas", "ServiceReadiness"]);
        string[] offered = [.. Objects(node: document).SelectMany(selector: EnumValues)];

        readiness["type"]?.GetValue<string>().ShouldBe(expected: "string");
        EnumValues(schema: readiness).ShouldBe(expected: ["Ready", "NotReady"]);
        offered.ShouldNotBeEmpty();
        offered.ShouldNotContain(expected: "Unknown", comparer: StringComparer.Ordinal);
    }

    /// <summary>
    /// The status operation is named <c>getServiceStatus</c> under the tag <c>service-status</c>, answers the
    /// status DTO for 200 and ProblemDetails for 500.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_DescribesTheStatusOperation()
    {
        JsonObject document = await GetDocumentAsync();

        JsonObject operation = Descend(root: document, names: ["paths", ApiRoutes.ServiceStatus, "get"]);
        JsonObject responses = Descend(root: operation, names: ["responses"]);

        operation["operationId"]?.GetValue<string>().ShouldBe(expected: "getServiceStatus");
        Strings(node: operation["tags"]).ShouldBe(expected: ["service-status"]);
        SchemaReference(responses: responses, statusCode: "200", mediaType: "application/json")
                .ShouldBe(expected: "#/components/schemas/ServiceStatusResponseDto");
        SchemaReference(responses: responses, statusCode: "500", mediaType: "application/problem+json")
                .ShouldBe(expected: "#/components/schemas/ProblemDetails");
    }

    /// <summary>
    /// ProblemDetails has the member <c>traceId</c>, a string or null, because every error body carries one.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_GivesProblemDetailsATraceId()
    {
        JsonObject document = await GetDocumentAsync();

        JsonObject traceId = Descend(
                root: document,
                names: ["components", "schemas", "ProblemDetails", "properties", "traceId"]);

        Strings(node: traceId["type"]).ShouldBe(expected: ["null", "string"], ignoreOrder: true);
    }

    /// <summary>
    /// A number is typed as a number: the <c>status</c> of ProblemDetails is an integer or null, with no string
    /// alternative and no pattern for a number written as a string.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_TypesNumbersAsNumbers()
    {
        JsonObject document = await GetDocumentAsync();

        JsonObject status = Descend(
                root: document,
                names: ["components", "schemas", "ProblemDetails", "properties", "status"]);

        Strings(node: status["type"]).ShouldBe(expected: ["null", "integer"], ignoreOrder: true);
        status["pattern"].ShouldBeNull();
    }

    /// <summary>
    /// No schema under <c>components</c> holds a description, so no code comment reaches the document.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_HasNoSchemaDescriptions()
    {
        JsonObject document = await GetDocumentAsync();

        JsonObject schemas = Descend(root: document, names: ["components", "schemas"]);
        List<string> described = [];
        CollectDescribed(node: schemas, pointer: "#/components/schemas", isPropertyMap: false, described: described);

        schemas.Count.ShouldBeGreaterThan(expected: 0);
        described.ShouldBeEmpty();
    }

    /// <summary>
    /// No operation holds a summary or a description, and neither does a parameter or a request body, so no code
    /// comment reaches the document through an operation. The one text of an operation is the description that
    /// OpenAPI requires of every answer, and it is the standard reason phrase of the status code.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_HasNoOperationText()
    {
        JsonObject document = await GetDocumentAsync();

        JsonObject[] operations =
        [
            .. Descend(root: document, names: ["paths"]).SelectMany(selector: path => Operations(pathItem: path.Value)),
        ];

        operations.ShouldNotBeEmpty();
        operations.SelectMany(selector: TextMembers).ShouldBeEmpty();
        operations.SelectMany(selector: AnswersWithOtherText).ShouldBeEmpty();
    }

    /// <summary>
    /// The OpenAPI package brings a source generator that compiles the XML comments of a project into its
    /// assembly and copies them into the document. The build removes it, so the HTTP layer, the host and this test
    /// assembly hold none of its code.
    /// </summary>
    [Fact]
    public void Build_AnyProject_AddsNoXmlCommentCode()
    {
        Assembly[] assemblies =
        [
            typeof(ApiRegistration).Assembly,
            typeof(Program).Assembly,
            typeof(ApiContractTests).Assembly,
        ];

        string[] generated =
        [
            .. assemblies.SelectMany(selector: assembly => assembly.GetTypes())
                    .Where(predicate: IsXmlCommentCode)
                    .Select(selector: type => $"{type.Assembly.GetName().Name}: {type.FullName}"),
        ];

        generated.ShouldBeEmpty();
    }

    /// <summary>
    /// The copy of the contract that is committed in the web app equals the document the host serves. The two are
    /// compared as JSON values, so the layout of the copy does not matter. Nobody types the copy by hand: a
    /// change of the HTTP contract is followed by the command that writes it.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task OpenApiDocument_CommittedCopy_EqualsTheServedDocument()
    {
        JsonObject served = await GetDocumentAsync();

        JsonObject copy = await ReadCommittedCopyAsync();

        JsonNode.DeepEquals(node1: copy, node2: served).ShouldBeTrue(customMessage: CopyAdvice);
    }

    /// <summary>
    /// The committed copy holds only paths under <c>/api/</c>, names no server address and nowhere holds the text
    /// of the monitoring route, which the web app's check of its contract folder searches for.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task OpenApiDocument_CommittedCopy_HoldsOnlyProductPathsAndNoServer()
    {
        string text = await ReadCommittedCopyTextAsync();
        JsonObject copy = await ReadCommittedCopyAsync();

        string[] paths = [.. Descend(root: copy, names: ["paths"]).Select(selector: path => path.Key)];

        paths.ShouldNotBeEmpty();
        paths.Where(predicate: path => !IsProductPath(path: path)).ShouldBeEmpty();
        copy["servers"].ShouldBeNull();
        text.ShouldNotContain(expected: ApiRoutes.Health, caseSensitivity: Case.Sensitive);
    }

    private const string DocumentPath = "/openapi/v1.json";
    private const string DocumentTitle = "Resume Constructor API";
    private const string ProductPathPrefix = "/api/";
    private const string CommittedCopyPath = "src/frontend/user-app/contract/api.json";

    private const string CopyCommand =
            "Run `pnpm run contract:write` in src/frontend/user-app while the backend runs in the Development "
                    + "environment, and commit the file it writes.";

    private const string CopyAdvice =
            $"The committed copy {CommittedCopyPath} differs from the document the host serves at {DocumentPath}. "
                    + CopyCommand;

    private const string MissingCopyAdvice =
            $"The committed copy {CommittedCopyPath} of the document the host serves at {DocumentPath} is missing. "
                    + CopyCommand;

    private static async Task<string> ReadCommittedCopyTextAsync()
    {
        string path = RepositoryRoot.PathOf(relativePath: CommittedCopyPath);
        File.Exists(path: path).ShouldBeTrue(customMessage: MissingCopyAdvice);

        return await File.ReadAllTextAsync(
                path: path,
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private static async Task<JsonObject> ReadCommittedCopyAsync()
    {
        var copy = JsonNode.Parse(json: await ReadCommittedCopyTextAsync());
        copy.ShouldNotBeNull(customMessage: CopyAdvice);
        return copy.AsObject();
    }

    private static async Task<JsonObject> GetDocumentAsync()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(
                requestUri: DocumentPath,
                cancellationToken: TestContext.Current.CancellationToken);
        string body = await response.Content.ReadAsStringAsync(
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        var document = JsonNode.Parse(json: body);
        document.ShouldNotBeNull();
        return document.AsObject();
    }

    private static JsonObject Descend(JsonObject root, IReadOnlyList<string> names)
    {
        JsonObject current = root;
        foreach (string name in names)
        {
            JsonNode? child = current[name];
            child.ShouldNotBeNull(customMessage: $"The document has no member '{name}' on the way to it.");
            current = child.AsObject();
        }

        return current;
    }

    private static string? SchemaReference(JsonObject responses, string statusCode, string mediaType)
    {
        JsonObject schema = Descend(root: responses, names: [statusCode, "content", mediaType, "schema"]);
        return schema["$ref"]?.GetValue<string>();
    }

    private static string[] Strings(JsonNode? node)
    {
        return node is JsonArray array
                ? [.. array.Select(selector: item => item?.GetValue<string>()).OfType<string>()]
                : [];
    }

    private static string[] EnumValues(JsonObject schema)
    {
        return Strings(node: schema["enum"]);
    }

    private static IEnumerable<JsonObject> Objects(JsonNode? node)
    {
        if (node is JsonArray array)
        {
            return array.SelectMany(selector: Objects);
        }

        return node is JsonObject item
                ? item.SelectMany(selector: member => Objects(node: member.Value)).Prepend(element: item)
                : [];
    }

    private static IEnumerable<JsonObject> Operations(JsonNode? pathItem)
    {
        return pathItem is JsonObject members
                ? members.Select(selector: member => member.Value)
                        .OfType<JsonObject>()
                        .Where(predicate: member => member.ContainsKey(propertyName: "responses"))
                : [];
    }

    private static IEnumerable<string> TextMembers(JsonObject operation)
    {
        IEnumerable<JsonObject> parameters = operation["parameters"] is JsonArray items
                ? items.OfType<JsonObject>()
                : [];
        IEnumerable<JsonObject> bodies = operation["requestBody"] is JsonObject body ? [body] : [];
        return parameters.Concat(second: bodies)
                .Prepend(element: operation)
                .SelectMany(selector: item => item.Select(selector: member => member.Key))
                .Where(predicate: IsTextKeyword);
    }

    private static bool IsTextKeyword(string name)
    {
        return IsKeyword(name: name, keyword: "summary") || IsKeyword(name: name, keyword: "description");
    }

    private static IEnumerable<string> AnswersWithOtherText(JsonObject operation)
    {
        return Descend(root: operation, names: ["responses"])
                .Select(selector: answer => new
                {
                    StatusCode = answer.Key,
                    Text = answer.Value?["description"]?.GetValue<string>(),
                })
                .Where(predicate: answer => !IsReasonPhrase(statusCode: answer.StatusCode, text: answer.Text))
                .Select(selector: answer => $"{answer.StatusCode}: {answer.Text}");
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

    private static void CollectDescribed(JsonNode? node, string pointer, bool isPropertyMap, List<string> described)
    {
        if (node is JsonArray array)
        {
            foreach (JsonNode? item in array)
            {
                CollectDescribed(node: item, pointer: pointer, isPropertyMap: false, described: described);
            }
        }

        if (node is not JsonObject members)
        {
            return;
        }

        foreach (KeyValuePair<string, JsonNode?> member in members)
        {
            if (!isPropertyMap && IsKeyword(name: member.Key, keyword: "description"))
            {
                described.Add(item: pointer);
            }

            CollectDescribed(
                    node: member.Value,
                    pointer: $"{pointer}/{member.Key}",
                    isPropertyMap: !isPropertyMap && IsKeyword(name: member.Key, keyword: "properties"),
                    described: described);
        }
    }

    private static bool IsXmlCommentCode(Type type)
    {
        string name = type.FullName ?? type.Name;
        return name.Contains(value: "Microsoft.AspNetCore.OpenApi.Generated", comparisonType: StringComparison.Ordinal)
                || name.Contains(value: "OpenApiXmlCommentSupport", comparisonType: StringComparison.Ordinal);
    }

    private static bool IsKeyword(string name, string keyword)
    {
        return string.Equals(a: name, b: keyword, comparisonType: StringComparison.Ordinal);
    }

    private static bool IsProductPath(string path)
    {
        return path.StartsWith(value: ProductPathPrefix, comparisonType: StringComparison.Ordinal)
                && path[ProductPathPrefix.Length..].Split(separator: '/').All(predicate: IsProductSegment);
    }

    private static bool IsProductSegment(string segment)
    {
        if (segment.Length > 2 && segment[0] == '{' && segment[^1] == '}')
        {
            return true;
        }

        return IsKebabCase(segment: segment) && !IsVersion(segment: segment);
    }

    private static bool IsKebabCase(string segment)
    {
        return segment.Length > 0
                && segment[0] != '-'
                && segment[^1] != '-'
                && !segment.Contains(value: "--", comparisonType: StringComparison.Ordinal)
                && segment.All(predicate: IsKebabCharacter);
    }

    private static bool IsKebabCharacter(char character)
    {
        return character is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-';
    }

    private static bool IsVersion(string segment)
    {
        return segment.Length > 1 && segment[0] == 'v' && segment[1..].All(predicate: char.IsAsciiDigit);
    }
}
