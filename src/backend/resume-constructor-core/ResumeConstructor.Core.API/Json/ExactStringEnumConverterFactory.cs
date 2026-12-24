using System;
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ResumeConstructor.Core.API.Json;

/// <summary>
/// Creates an <see cref="ExactStringEnumConverter{TEnum}"/> for every enum type, so each enum crosses the wire only
/// as its exact pinned names. A nullable enum uses the same converter through the serializer's nullable
/// wrapper.
/// </summary>
internal sealed class ExactStringEnumConverterFactory : JsonConverterFactory
{
    /// <inheritdoc />
    public override bool CanConvert(Type typeToConvert)
    {
        return typeToConvert.IsEnum;
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">A member has no pinned name, or two members collide.</exception>
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        Type converterType = typeof(ExactStringEnumConverter<>).MakeGenericType(typeArguments: typeToConvert);
        object? converter = Activator.CreateInstance(
                type: converterType,
                bindingAttr: BindingFlags.Instance | BindingFlags.Public | BindingFlags.DoNotWrapExceptions,
                binder: null,
                args: null,
                culture: CultureInfo.InvariantCulture);
        return converter as JsonConverter
                ?? throw new InvalidOperationException(message: $"No converter was created for {typeToConvert}.");
    }
}
