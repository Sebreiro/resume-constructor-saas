using System.Text.Json;
using System.Text.Json.Serialization;

namespace ResumeConstructor.Core.API.Json;

/// <summary>
/// The shared JSON serializer settings of the HTTP contract, configured once: camelCase property names,
/// enums as their exact pinned names, null properties omitted on write, unknown request properties ignored, a
/// missing constructor parameter or a null in a non-nullable field rejected before app code runs, and a number
/// read and written only as a JSON number, never as a string, so the published document types it as a number.
/// </summary>
internal static class JsonContract
{
    /// <summary>
    /// Applies the contract settings to serializer options. The host applies it to the HTTP JSON options; if
    /// controllers are added later, it is applied to their JSON options too.
    /// </summary>
    /// <param name="options">The options to configure.</param>
    internal static void Configure(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip;
        options.RespectRequiredConstructorParameters = true;
        options.RespectNullableAnnotations = true;
        options.NumberHandling = JsonNumberHandling.Strict;
        options.Converters.Add(item: new ExactStringEnumConverterFactory());
    }
}
