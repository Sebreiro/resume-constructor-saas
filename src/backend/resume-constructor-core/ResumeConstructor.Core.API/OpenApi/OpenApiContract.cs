using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace ResumeConstructor.Core.API.OpenApi;

/// <summary>
/// The shape of the published OpenAPI document, configured once: a fixed title and no server address, so the
/// document is the same on every machine; every enum as the string names its members pin, without the zero
/// member, so the document never offers <c>Unknown</c>; the <c>traceId</c> that every error body carries; and no
/// text taken from the code, so no code comment leaves the server. The generator of the package reads the XML
/// comments of handlers and DTOs. A schema transformer clears the description of each schema as it is made, and
/// the document transformer, which runs last, clears what is added after that: the summary and the description
/// of an operation, of its parameters and of its request body, and the description beside a reference to a
/// schema. The description of an answer stays: OpenAPI requires it, and it is the reason phrase of the status
/// code.
/// </summary>
internal static class OpenApiContract
{
    /// <summary>The name of the one published document; it is the last part of the document's address.</summary>
    internal const string DocumentName = "v1";

    /// <summary>The title of the published document.</summary>
    internal const string DocumentTitle = "Resume Constructor API";

    /// <summary>Adds the transformers that shape the published document to the OpenAPI options.</summary>
    /// <param name="options">The options to configure.</param>
    internal static void Configure(OpenApiOptions options)
    {
        options.AddDocumentTransformer(transformer: ShapeDocument);
        options.AddSchemaTransformer(transformer: WriteEnumAsPinnedNames);
        options.AddSchemaTransformer(transformer: ClearDescriptionAndAddTraceId);
    }

    private const string TraceIdProperty = "traceId";

    private static Task ShapeDocument(
            OpenApiDocument document,
            OpenApiDocumentTransformerContext context,
            CancellationToken cancellationToken)
    {
        document.Info.Title = DocumentTitle;
        document.Servers = null;
        foreach (OpenApiOperation operation in document.Paths.Values.SelectMany(selector: OperationsOf))
        {
            ClearText(operation: operation);
        }

        foreach (IOpenApiSchema schema in ComponentSchemasOf(document: document))
        {
            ClearDescriptions(schema: schema);
        }

        return Task.CompletedTask;
    }

    private static Task WriteEnumAsPinnedNames(
            OpenApiSchema schema,
            OpenApiSchemaTransformerContext context,
            CancellationToken cancellationToken)
    {
        Type type = Nullable.GetUnderlyingType(nullableType: context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;
        if (type.IsEnum)
        {
            schema.Type = JsonSchemaType.String;
            schema.Enum = [.. PinnedNames(enumType: type).Select(selector: ToJsonNode)];
        }

        return Task.CompletedTask;
    }

    private static Task ClearDescriptionAndAddTraceId(
            OpenApiSchema schema,
            OpenApiSchemaTransformerContext context,
            CancellationToken cancellationToken)
    {
        schema.Description = null;
        if (context.JsonTypeInfo.Type == typeof(ProblemDetails))
        {
            schema.Properties ??= new Dictionary<string, IOpenApiSchema>(comparer: StringComparer.Ordinal);
            schema.Properties[TraceIdProperty] = new OpenApiSchema
            {
                Type = JsonSchemaType.String | JsonSchemaType.Null,
            };
        }

        return Task.CompletedTask;
    }

    private static IEnumerable<OpenApiOperation> OperationsOf(IOpenApiPathItem path)
    {
        return path.Operations is null ? [] : path.Operations.Values;
    }

    private static IEnumerable<IOpenApiSchema> ComponentSchemasOf(OpenApiDocument document)
    {
        return document.Components?.Schemas is null ? [] : document.Components.Schemas.Values;
    }

    private static void ClearText(OpenApiOperation operation)
    {
        operation.Summary = null;
        operation.Description = null;
        foreach (IOpenApiParameter parameter in operation.Parameters ?? [])
        {
            parameter.Description = null;
        }

        if (operation.RequestBody is not null)
        {
            operation.RequestBody.Description = null;
        }
    }

    private static void ClearDescriptions(IOpenApiSchema schema)
    {
        schema.Description = null;
        if (schema is OpenApiSchemaReference)
        {
            return;
        }

        foreach (IOpenApiSchema child in ChildrenOf(schema: schema))
        {
            ClearDescriptions(schema: child);
        }
    }

    private static IEnumerable<IOpenApiSchema> ChildrenOf(IOpenApiSchema schema)
    {
        IEnumerable<IOpenApiSchema?> children =
        [
            .. schema.Properties?.Values ?? [],
            .. schema.AllOf ?? [],
            .. schema.AnyOf ?? [],
            .. schema.OneOf ?? [],
            schema.Items,
            schema.AdditionalProperties,
            schema.Not,
        ];
        return children.OfType<IOpenApiSchema>();
    }

    private static IEnumerable<string> PinnedNames(Type enumType)
    {
        return enumType.GetFields(bindingAttr: BindingFlags.Public | BindingFlags.Static)
                .Select(selector: field => new
                {
                    Value = Convert.ToInt64(value: field.GetRawConstantValue(), provider: CultureInfo.InvariantCulture),
                    field.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name,
                })
                .Where(predicate: member => member.Value != 0)
                .OrderBy(keySelector: member => member.Value)
                .Select(selector: member => member.Name)
                .OfType<string>();
    }

    private static JsonNode ToJsonNode(string name)
    {
        return JsonValue.Create(value: name);
    }
}
