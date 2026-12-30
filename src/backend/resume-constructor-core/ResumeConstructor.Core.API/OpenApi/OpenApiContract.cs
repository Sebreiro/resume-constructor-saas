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
/// description on a schema. The source generator of the package that copies XML comments into the document is
/// removed from the build in <c>Directory.Build.targets</c>, so no code comment reaches an operation either.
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
