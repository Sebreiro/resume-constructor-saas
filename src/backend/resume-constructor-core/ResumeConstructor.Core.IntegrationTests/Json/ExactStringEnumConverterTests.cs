using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using ResumeConstructor.Core.API.Abstractions.Health;
using ResumeConstructor.Core.API.Json;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Json;

/// <summary>
/// Proofs of the exact-match enum converter: an enum crosses the wire only as one of its exact pinned
/// names, and <c>Unknown</c> is neither read nor written.
/// </summary>
public sealed class ExactStringEnumConverterTests
{
    /// <summary>A pinned name reads as its member, and the member writes as its pinned name.</summary>
    [Fact]
    public void Converter_PinnedName_RoundTrips()
    {
        HealthCheckStatus read = JsonSerializer.Deserialize<HealthCheckStatus>(json: "\"Healthy\"", options: _options);
        string written = JsonSerializer.Serialize(value: HealthCheckStatus.Healthy, options: _options);

        read.ShouldBe(expected: HealthCheckStatus.Healthy);
        written.ShouldBe(expected: "\"Healthy\"");
    }

    /// <summary>
    /// Anything but an exact pinned name is rejected: numbers, numeric strings, other casing, surrounding whitespace,
    /// comma-joined names, the <c>Unknown</c> name, <see langword="null"/> and non-string tokens.
    /// </summary>
    /// <param name="json">The JSON value to read.</param>
    [Theory]
    [InlineData("1")]
    [InlineData("\"1\"")]
    [InlineData("\"healthy\"")]
    [InlineData("\"HEALTHY\"")]
    [InlineData("\" Healthy\"")]
    [InlineData("\"Healthy \"")]
    [InlineData("\"Healthy, Degraded\"")]
    [InlineData("\"Healthy,Degraded\"")]
    [InlineData("\"Unknown\"")]
    [InlineData("\"\"")]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("{}")]
    [InlineData("[\"Healthy\"]")]
    public void Converter_InvalidInput_IsRejected(string json)
    {
        Should.Throw<JsonException>(
                actual: () => JsonSerializer.Deserialize<HealthCheckStatus>(json: json, options: _options));
    }

    /// <summary>
    /// The message of a refused text names the enum and not the text, as a value and as the key of a dictionary: a log
    /// can hold the message, and the text can be anything a user wrote.
    /// </summary>
    [Fact]
    public void Converter_RefusedText_IsNotInTheMessage()
    {
        const string Text = "a private text";

        JsonException ofValue = Should.Throw<JsonException>(
                actual: () => JsonSerializer.Deserialize<HealthCheckStatus>(json: $"\"{Text}\"", options: _options));
        JsonException ofKey = Should.Throw<JsonException>(
                actual: () => JsonSerializer.Deserialize<Dictionary<HealthCheckStatus, int>>(
                        json: $$"""{"{{Text}}":2}""",
                        options: _options));

        foreach (JsonException refused in (JsonException[])[ofValue, ofKey])
        {
            refused.Message.ShouldContain(expected: nameof(HealthCheckStatus));
            refused.Message.ShouldNotContain(expected: Text);
        }
    }

    /// <summary>Writing <c>Unknown</c> throws, so the API never emits it.</summary>
    [Fact]
    public void Converter_WriteUnknown_Throws()
    {
        Should.Throw<JsonException>(
                actual: () => JsonSerializer.Serialize(value: HealthCheckStatus.Unknown, options: _options));
    }

    /// <summary>Writing a value that is not a declared member throws instead of writing a number.</summary>
    [Fact]
    public void Converter_WriteUndeclaredValue_Throws()
    {
        Should.Throw<JsonException>(
                actual: () => JsonSerializer.Serialize(value: (HealthCheckStatus)99, options: _options));
    }

    /// <summary>
    /// An enum that is the key of a dictionary is written and read as its pinned name, like an enum value.
    /// </summary>
    [Fact]
    public void Converter_DictionaryKey_RoundTrips()
    {
        var counts = new Dictionary<HealthCheckStatus, int> { [HealthCheckStatus.Degraded] = 2 };

        string written = JsonSerializer.Serialize(value: counts, options: _options);
        Dictionary<HealthCheckStatus, int>? read = JsonSerializer.Deserialize<Dictionary<HealthCheckStatus, int>>(
                json: written,
                options: _options);

        written.ShouldBe(expected: "{\"Degraded\":2}");
        read.ShouldNotBeNull()[HealthCheckStatus.Degraded].ShouldBe(expected: 2);
    }

    /// <summary>
    /// A dictionary key that is not an exact pinned name is rejected, and <c>Unknown</c> is never written as a key.
    /// </summary>
    [Fact]
    public void Converter_InvalidDictionaryKey_IsRejected()
    {
        var unknown = new Dictionary<HealthCheckStatus, int> { [HealthCheckStatus.Unknown] = 1 };

        Should.Throw<JsonException>(
                actual: () => JsonSerializer.Deserialize<Dictionary<HealthCheckStatus, int>>(
                        json: "{\"degraded\":2}",
                        options: _options));
        Should.Throw<JsonException>(actual: () => JsonSerializer.Serialize(value: unknown, options: _options));
    }

    /// <summary>A nullable enum reads <see langword="null"/> as null and a pinned name as its member.</summary>
    [Fact]
    public void Converter_NullableEnum_ReadsNullAndPinnedName()
    {
        HealthCheckStatus? absent = JsonSerializer.Deserialize<HealthCheckStatus?>(json: "null", options: _options);
        HealthCheckStatus? present = JsonSerializer.Deserialize<HealthCheckStatus?>(
                json: "\"Degraded\"",
                options: _options);

        absent.ShouldBeNull();
        present.ShouldBe(expected: HealthCheckStatus.Degraded);
    }

    /// <summary>A nullable enum still rejects a name that is not pinned exactly.</summary>
    [Fact]
    public void Converter_NullableEnum_RejectsOtherCasing()
    {
        Should.Throw<JsonException>(
                actual: () => JsonSerializer.Deserialize<HealthCheckStatus?>(json: "\"degraded\"", options: _options));
    }

    /// <summary>The factory claims every enum type and no other type.</summary>
    [Fact]
    public void Factory_CanConvert_OnlyEnums()
    {
        var factory = new ExactStringEnumConverterFactory();

        factory.CanConvert(typeToConvert: typeof(HealthCheckStatus)).ShouldBeTrue();
        factory.CanConvert(typeToConvert: typeof(int)).ShouldBeFalse();
        factory.CanConvert(typeToConvert: typeof(string)).ShouldBeFalse();
    }

    /// <summary>
    /// An enum with a member that has no pinned name makes the factory throw when it creates a converter.
    /// </summary>
    [Fact]
    public void Converter_EnumWithoutPinnedNames_IsRejectedAtCreation()
    {
        var factory = new ExactStringEnumConverterFactory();

        InvalidOperationException exception = Should.Throw<InvalidOperationException>(
                actual: () => factory.CreateConverter(typeToConvert: typeof(PartlyPinnedStatus), options: _options));

        exception.Message.ShouldContain(expected: nameof(PartlyPinnedStatus.NotPinned));
    }

    /// <summary>
    /// An enum whose members share a pinned name makes the factory throw when it creates a converter.
    /// </summary>
    [Fact]
    public void Converter_DuplicatePinnedName_IsRejectedAtCreation()
    {
        var factory = new ExactStringEnumConverterFactory();

        InvalidOperationException exception = Should.Throw<InvalidOperationException>(
                actual: () => factory.CreateConverter(
                        typeToConvert: typeof(DuplicatePinnedStatus),
                        options: _options));

        exception.Message.ShouldContain(expected: "Same");
    }

    private static readonly JsonSerializerOptions _options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(item: new ExactStringEnumConverterFactory());
        return options;
    }

    private enum PartlyPinnedStatus
    {
        [JsonStringEnumMemberName("Unknown")]
        Unknown = 0,

        [JsonStringEnumMemberName("Pinned")]
        Pinned = 1,

        NotPinned = 2,
    }

    private enum DuplicatePinnedStatus
    {
        [JsonStringEnumMemberName("Unknown")]
        Unknown = 0,

        [JsonStringEnumMemberName("Same")]
        First = 1,

        [JsonStringEnumMemberName("Same")]
        Second = 2,
    }
}
