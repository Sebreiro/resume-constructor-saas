using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.OpenApi;

/// <summary>
/// Proofs of how the published document describes error answers and the answers of an operation: the members of
/// <c>ProblemDetails</c>, the values of the two code enums, which members of a DTO are required, and that every
/// operation declares a success answer and describes every error answer as a problem body. The document is read
/// as JSON values, the way a generator reads it.
/// </summary>
public sealed class ProblemDocumentTests
{
    /// <summary>
    /// ProblemDetails has the members <c>traceId</c>, <c>code</c> and <c>errors</c>; <c>errors</c> is a list, and
    /// an item of it has the members <c>field</c>, <c>code</c> and <c>limit</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_GivesProblemDetailsACodeAndErrors()
    {
        JsonObject document = await GetDocumentAsync();

        JsonObject members = Descend(root: document, names: [.. _schemas, "ProblemDetails", "properties"]);
        JsonObject errors = Resolve(document: document, schema: Descend(root: members, names: ["errors"]));
        JsonObject item = Resolve(document: document, schema: Descend(root: errors, names: ["items"]));

        MemberNames(node: members).ShouldContain(expected: "traceId", comparer: StringComparer.Ordinal);
        MemberNames(node: members).ShouldContain(expected: "code", comparer: StringComparer.Ordinal);
        Strings(node: errors["type"]).ShouldContain(expected: "array", comparer: StringComparer.Ordinal);
        MemberNames(node: Descend(root: item, names: ["properties"]))
                .ShouldBe(expected: ["field", "code", "limit"], ignoreOrder: true);
    }

    /// <summary>
    /// The problem codes are the eighteen names and the field error codes the five names, each as a string, in the
    /// order of the enum, and neither list offers <c>Unknown</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_ListsTheCodesWithoutUnknown()
    {
        JsonObject document = await GetDocumentAsync();

        JsonObject schemas = Descend(root: document, names: _schemas);
        JsonObject problemCode = Descend(root: schemas, names: ["ProblemCode"]);
        JsonObject fieldErrorCode = Descend(root: schemas, names: ["FieldErrorCode"]);

        problemCode["type"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: "string");
        Strings(node: problemCode["enum"]).ShouldBe(expected: _problemCodes);
        fieldErrorCode["type"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: "string");
        Strings(node: fieldErrorCode["enum"]).ShouldBe(expected: _fieldErrorCodes);
    }

    /// <summary>
    /// A nullable member of a response DTO is not required: a field error requires <c>field</c> and
    /// <c>code</c> and not <c>limit</c>, because the JSON contract leaves a null member out of an answer.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_LeavesNullableAnswerMembersOutOfRequired()
    {
        JsonObject document = await GetDocumentAsync();

        JsonObject fieldError = Descend(root: document, names: [.. _schemas, "FieldErrorResponseDto"]);

        MemberNames(node: Descend(root: fieldError, names: ["properties"]))
                .ShouldContain(expected: "limit", comparer: StringComparer.Ordinal);
        Strings(node: fieldError["required"]).ShouldBe(expected: ["field", "code"], ignoreOrder: true);
    }

    /// <summary>A request DTO keeps its required list: the sign-up request requires its six members.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_KeepsEveryRequestMemberRequired()
    {
        JsonObject document = await GetDocumentAsync();

        JsonObject signUp = Descend(root: document, names: [.. _schemas, "SignUpRequestDto"]);

        Strings(node: signUp["required"]).ShouldBe(expected: _signUpMembers, ignoreOrder: true);
    }

    /// <summary>
    /// Every operation declares an answer whose status code starts with 2, so a client generator knows the type
    /// of every call. A document without an operation fails the test.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_EveryOperationDeclaresASuccessAnswer()
    {
        JsonObject document = await GetDocumentAsync();

        KeyValuePair<string, JsonObject>[] operations = Operations(document: document);
        string[] withoutSuccess =
        [
            .. operations.Where(predicate: operation => !Answers(operation: operation.Value).Any(predicate: IsSuccess))
                    .Select(selector: operation => operation.Key),
        ];

        operations.ShouldNotBeEmpty();
        withoutSuccess.ShouldBeEmpty();
    }

    /// <summary>
    /// Every answer with a status code from 400 on is described as <c>application/problem+json</c> with the
    /// schema <c>ProblemDetails</c>. A document without such an answer fails the test.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetOpenApiDocument_Development_EveryErrorAnswerIsProblemDetails()
    {
        JsonObject document = await GetDocumentAsync();

        KeyValuePair<string, JsonNode?>[] errorAnswers =
        [
            .. Operations(document: document)
                    .SelectMany(selector: operation => Answers(operation: operation.Value)
                            .Where(predicate: IsError)
                            .Select(selector: answer => KeyValuePair.Create(
                                    key: $"{operation.Key} {answer.Key}",
                                    value: answer.Value))),
        ];
        string[] otherAnswers =
        [
            .. errorAnswers.Where(predicate: answer => !IsProblemDetails(answer: answer.Value))
                    .Select(selector: answer => answer.Key),
        ];

        errorAnswers.ShouldNotBeEmpty();
        otherAnswers.ShouldBeEmpty();
    }

    private const string DocumentPath = "/openapi/v1.json";
    private const string ProblemMediaType = "application/problem+json";
    private const string ProblemDetailsReference = "#/components/schemas/ProblemDetails";
    private const string ReferencePrefix = "#/";
    private const int FirstErrorStatusCode = 400;

    private static readonly string[] _schemas = ["components", "schemas"];

    private static readonly string[] _problemCodes =
    [
        "ValidationFailed",
        "InvalidCredentials",
        "NotSignedIn",
        "EmailNotVerified",
        "DocumentsChanged",
        "LinkInvalid",
        "RateLimited",
        "RequestHeaderMissing",
        "LastSignInMethod",
        "PasswordAlreadySet",
        "GoogleAlreadyConnected",
        "GoogleSignUpExpired",
        "NotFound",
        "ItemChanged",
        "OrderChanged",
        "LastRole",
        "ListFull",
        "LibraryFull",
    ];

    private static readonly string[] _fieldErrorCodes = ["Required", "InvalidEmail", "TooShort", "TooLong", "Invalid"];

    private static readonly string[] _signUpMembers =
    [
        "email",
        "password",
        "acceptsDocuments",
        "termsVersion",
        "privacyVersion",
        "language",
    ];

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

    private static JsonObject Resolve(JsonObject document, JsonObject schema)
    {
        string? reference = schema["$ref"]?.GetValue<string>();
        if (reference is null)
        {
            return schema;
        }

        reference.ShouldStartWith(expected: ReferencePrefix);
        return Descend(root: document, names: reference[ReferencePrefix.Length..].Split(separator: '/'));
    }

    private static KeyValuePair<string, JsonObject>[] Operations(JsonObject document)
    {
        return
        [
            .. Descend(root: document, names: ["paths"])
                    .SelectMany(selector: path => DocumentText.Operations(pathItem: path.Value)
                            .Select(selector: operation => KeyValuePair.Create(
                                    key: $"{operation.GetPropertyName()} {path.Key}",
                                    value: operation))),
        ];
    }

    private static JsonObject Answers(JsonObject operation)
    {
        return Descend(root: operation, names: ["responses"]);
    }

    private static bool IsSuccess(KeyValuePair<string, JsonNode?> answer)
    {
        return answer.Key.StartsWith(value: '2');
    }

    private static bool IsError(KeyValuePair<string, JsonNode?> answer)
    {
        bool isNumber = int.TryParse(
                s: answer.Key,
                style: NumberStyles.None,
                provider: CultureInfo.InvariantCulture,
                result: out int statusCode);
        return !isNumber || statusCode >= FirstErrorStatusCode;
    }

    private static bool IsProblemDetails(JsonNode? answer)
    {
        string? reference = answer?["content"]?[ProblemMediaType]?["schema"]?["$ref"]?.GetValue<string>();
        return string.Equals(a: reference, b: ProblemDetailsReference, comparisonType: StringComparison.Ordinal);
    }

    private static string[] MemberNames(JsonObject node)
    {
        return [.. node.Select(selector: member => member.Key)];
    }

    private static string[] Strings(JsonNode? node)
    {
        return node switch
        {
            JsonArray array => [.. array.Select(selector: item => item?.GetValue<string>()).OfType<string>()],
            JsonValue value => [value.GetValue<string>()],
            _ => [],
        };
    }
}
