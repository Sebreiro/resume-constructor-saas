using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ResumeConstructor.Core.API.Json;

/// <summary>
/// Reads and writes an enum only as the exact names pinned with <see cref="JsonStringEnumMemberNameAttribute"/>,
/// as a value and as the key of a dictionary. Reading accepts a JSON string that equals a pinned name, compared
/// ordinally: no numbers, no case folding, no trimming and no comma-joined values. The member with value 0,
/// <c>Unknown</c>, is never read and never written. The message of a refused text names the enum and not the text,
/// because a log can hold the message and the text can be anything a client sent.
/// </summary>
/// <typeparam name="TEnum">The enum type.</typeparam>
internal sealed class ExactStringEnumConverter<TEnum> : JsonConverter<TEnum>
        where TEnum : struct, Enum
{
    /// <summary>Initializes a new instance of the <see cref="ExactStringEnumConverter{TEnum}"/> class.</summary>
    /// <exception cref="InvalidOperationException">
    /// A member of <typeparamref name="TEnum"/> has no pinned name, or two members share a name or a value.
    /// </exception>
    public ExactStringEnumConverter()
    {
        foreach (FieldInfo field in typeof(TEnum).GetFields(bindingAttr: BindingFlags.Public | BindingFlags.Static))
        {
            AddMember(field: field);
        }
    }

    /// <inheritdoc />
    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException(
                    message: $"A {typeof(TEnum).Name} value is a JSON string, but the token is {reader.TokenType}.");
        }

        return MemberOf(name: reader.GetString());
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value: NameOf(member: value));
    }

    /// <inheritdoc />
    public override TEnum ReadAsPropertyName(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
    {
        return MemberOf(name: reader.GetString());
    }

    /// <inheritdoc />
    public override void WriteAsPropertyName(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
    {
        writer.WritePropertyName(propertyName: NameOf(member: value));
    }

    private readonly Dictionary<string, TEnum> _membersByName = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<TEnum, string> _namesByMember = [];

    private TEnum MemberOf(string? name)
    {
        if (name is null || !_membersByName.TryGetValue(key: name, value: out TEnum member))
        {
            throw new JsonException(message: $"The text is not a {typeof(TEnum).Name} value.");
        }

        return member;
    }

    private string NameOf(TEnum member)
    {
        if (!_namesByMember.TryGetValue(key: member, value: out string? name))
        {
            throw new JsonException(message: $"{typeof(TEnum).Name} value '{member}' is not written to JSON; "
                    + "Unknown and undeclared values are never sent.");
        }

        return name;
    }

    private void AddMember(FieldInfo field)
    {
        string? name = field.GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name;
        if (name is null)
        {
            throw new InvalidOperationException(message: $"{typeof(TEnum).FullName}.{field.Name} has no "
                    + "[JsonStringEnumMemberName]; every enum member is pinned.");
        }

        TEnum member = Enum.Parse<TEnum>(value: field.Name);
        if (EqualityComparer<TEnum>.Default.Equals(x: member, y: default))
        {
            return;
        }

        if (!_membersByName.TryAdd(key: name, value: member) || !_namesByMember.TryAdd(key: member, value: name))
        {
            throw new InvalidOperationException(message: $"{typeof(TEnum).FullName} has two members with the "
                    + $"pinned name or the value of {field.Name} ('{name}'); every name and value is unique.");
        }
    }
}
