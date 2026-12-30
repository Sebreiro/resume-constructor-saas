using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.API.Abstractions.Health;
using ResumeConstructor.Core.API.Json;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace ResumeConstructor.Core.IntegrationTests.Json;

/// <summary>
/// Proofs of the shared JSON settings: camelCase names, nulls omitted on write, unknown properties
/// ignored on read, a missing constructor parameter or a null in a non-nullable field rejected, and a number
/// read only from a JSON number. The options are built like the host's: the web defaults, then
/// <c>JsonContract.Configure</c>.
/// </summary>
public sealed class JsonContractTests
{
    /// <summary>Property names are written in camelCase and enums as their pinned names.</summary>
    [Fact]
    public void JsonContract_Write_UsesCamelCaseAndPinnedNames()
    {
        var dto = new SampleResponseDto(totalCount: 2, status: HealthCheckStatus.Degraded, note: "slow");

        string json = JsonSerializer.Serialize(value: dto, options: _options);

        json.ShouldBe(expected: "{\"totalCount\":2,\"status\":\"Degraded\",\"note\":\"slow\"}");
    }

    /// <summary>A null property is left out of the written JSON.</summary>
    [Fact]
    public void JsonContract_NullProperty_IsOmitted()
    {
        var dto = new SampleResponseDto(totalCount: 2, status: HealthCheckStatus.Healthy, note: null);

        string json = JsonSerializer.Serialize(value: dto, options: _options);

        json.ShouldBe(expected: "{\"totalCount\":2,\"status\":\"Healthy\"}");
    }

    /// <summary>A request property the DTO does not declare is ignored.</summary>
    [Fact]
    public void JsonContract_UnknownProperty_IsIgnored()
    {
        SampleRequestDto? dto = JsonSerializer.Deserialize<SampleRequestDto>(
                json: "{\"name\":\"a\",\"status\":\"Healthy\",\"extra\":1}",
                options: _options);

        dto.ShouldNotBeNull();
        dto.Name.ShouldBe(expected: "a");
        dto.Status.ShouldBe(expected: HealthCheckStatus.Healthy);
    }

    /// <summary>An optional constructor parameter with a default value may be absent.</summary>
    [Fact]
    public void JsonContract_OptionalParameter_MayBeAbsent()
    {
        SampleRequestDto? dto = JsonSerializer.Deserialize<SampleRequestDto>(
                json: "{\"name\":\"a\",\"status\":\"Healthy\"}",
                options: _options);

        dto.ShouldNotBeNull();
        dto.Note.ShouldBeNull();
    }

    /// <summary>A missing required constructor parameter is rejected before app code runs.</summary>
    [Fact]
    public void JsonContract_MissingConstructorParameter_IsRejected()
    {
        Should.Throw<JsonException>(actual: () => JsonSerializer.Deserialize<SampleRequestDto>(
                json: "{\"status\":\"Healthy\"}",
                options: _options));
    }

    /// <summary>A null in a non-nullable constructor parameter is rejected before app code runs.</summary>
    [Fact]
    public void JsonContract_NullInNonNullableParameter_IsRejected()
    {
        Should.Throw<JsonException>(actual: () => JsonSerializer.Deserialize<SampleRequestDto>(
                json: "{\"name\":null,\"status\":\"Healthy\"}",
                options: _options));
    }

    /// <summary>A request enum is read with the exact-match converter, so other casing is rejected.</summary>
    [Fact]
    public void JsonContract_RequestEnumOtherCasing_IsRejected()
    {
        Should.Throw<JsonException>(actual: () => JsonSerializer.Deserialize<SampleRequestDto>(
                json: "{\"name\":\"a\",\"status\":\"healthy\"}",
                options: _options));
    }

    /// <summary>
    /// A number given as a JSON string is rejected, so a number crosses the wire only as a JSON number.
    /// </summary>
    [Fact]
    public void JsonContract_NumberAsString_IsRejected()
    {
        Should.Throw<JsonException>(actual: () => JsonSerializer.Deserialize<SampleCountRequestDto>(
                json: "{\"totalCount\":\"2\"}",
                options: _options));
    }

    /// <summary>A number given as a JSON number is read, so the strict setting rejects only the string form.</summary>
    [Fact]
    public void JsonContract_NumberAsNumber_IsRead()
    {
        SampleCountRequestDto? dto = JsonSerializer.Deserialize<SampleCountRequestDto>(
                json: "{\"totalCount\":2}",
                options: _options);

        dto.ShouldNotBeNull();
        dto.TotalCount.ShouldBe(expected: 2);
    }

    /// <summary>
    /// The real host's HTTP JSON options carry the shared settings: the exact-match enum converter, the flags
    /// that reject a missing or null required value, and strict numbers.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task JsonContract_RealHost_UsesSharedSettings()
    {
        await using var factory = new ResumeApiFactory();

        JsonSerializerOptions options =
                factory.Services.GetRequiredService<IOptions<HttpJsonOptions>>().Value.SerializerOptions;

        options.Converters.OfType<ExactStringEnumConverterFactory>().ShouldHaveSingleItem();
        options.PropertyNamingPolicy.ShouldBe(expected: JsonNamingPolicy.CamelCase);
        options.DefaultIgnoreCondition.ShouldBe(expected: JsonIgnoreCondition.WhenWritingNull);
        options.UnmappedMemberHandling.ShouldBe(expected: JsonUnmappedMemberHandling.Skip);
        options.RespectRequiredConstructorParameters.ShouldBeTrue();
        options.RespectNullableAnnotations.ShouldBeTrue();
        options.NumberHandling.ShouldBe(expected: JsonNumberHandling.Strict);
    }

    private static readonly JsonSerializerOptions _options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(defaults: JsonSerializerDefaults.Web);
        JsonContract.Configure(options: options);
        return options;
    }

    internal sealed class SampleRequestDto
    {
        public SampleRequestDto(string name, HealthCheckStatus status, string? note = null)
        {
            Name = name;
            Status = status;
            Note = note;
        }

        public string Name { get; }

        public HealthCheckStatus Status { get; }

        public string? Note { get; }
    }

    internal sealed class SampleCountRequestDto
    {
        public SampleCountRequestDto(int totalCount)
        {
            TotalCount = totalCount;
        }

        public int TotalCount { get; }
    }

    internal sealed class SampleResponseDto
    {
        public SampleResponseDto(int totalCount, HealthCheckStatus status, string? note)
        {
            TotalCount = totalCount;
            Status = status;
            Note = note;
        }

        public int TotalCount { get; }

        public HealthCheckStatus Status { get; }

        public string? Note { get; }
    }
}
