using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Health;

/// <summary>
/// Proofs of the health endpoint on the real host: the status code and the body follow the worst status of the
/// registered health checks, and the body holds only statuses and durations.
/// </summary>
public sealed class HealthEndpointTests
{
    /// <summary>A host with no failing check answers 200 with the overall status <c>Healthy</c>.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetHealth_NoFailingCheck_Returns200Healthy()
    {
        HealthResult result = await GetHealthAsync(testServices: null);

        result.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        result.Status.ShouldBe(expected: "Healthy");
    }

    /// <summary>
    /// A degraded check keeps the answer at 200 and shows in the body, with its own entry and no description.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetHealth_DegradedCheck_Returns200Degraded()
    {
        HealthResult result = await GetHealthAsync(testServices: AddDegradedCheck);

        result.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        result.Status.ShouldBe(expected: "Degraded");
        result.Body.ShouldContain(expected: SampleCheckName);
        result.Body.ShouldNotContain(expected: SecretDescription);
    }

    /// <summary>An unhealthy check turns the answer into 503 with the overall status <c>Unhealthy</c>.</summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetHealth_UnhealthyCheck_Returns503Unhealthy()
    {
        HealthResult result = await GetHealthAsync(testServices: AddUnhealthyCheck);

        result.StatusCode.ShouldBe(expected: HttpStatusCode.ServiceUnavailable);
        result.Status.ShouldBe(expected: "Unhealthy");
        result.Body.ShouldNotContain(expected: SecretDescription);
    }

    private const string SampleCheckName = "sample";
    private const string SecretDescription = "SECRET-CHECK-DESCRIPTION";

    private static async Task<HealthResult> GetHealthAsync(Action<IServiceCollection>? testServices)
    {
        await using var factory = new ResumeApiFactory(testServices: testServices);
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(
                requestUri: ApiRoutes.Health,
                cancellationToken: TestContext.Current.CancellationToken);
        string body = await response.Content.ReadAsStringAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(json: body);
        return new HealthResult(
                statusCode: response.StatusCode,
                status: document.RootElement.GetProperty(propertyName: "status").GetString(),
                body: body);
    }

    private static void AddDegradedCheck(IServiceCollection services)
    {
        services.AddHealthChecks().AddCheck(
                name: SampleCheckName,
                check: () => HealthCheckResult.Degraded(description: SecretDescription),
                tags: ["non-critical"]);
    }

    private static void AddUnhealthyCheck(IServiceCollection services)
    {
        services.AddHealthChecks().AddCheck(
                name: SampleCheckName,
                check: () => HealthCheckResult.Unhealthy(description: SecretDescription),
                tags: ["critical"]);
    }

    private sealed class HealthResult
    {
        internal HealthResult(HttpStatusCode statusCode, string? status, string body)
        {
            StatusCode = statusCode;
            Status = status;
            Body = body;
        }

        internal HttpStatusCode StatusCode { get; }

        internal string? Status { get; }

        internal string Body { get; }
    }
}
