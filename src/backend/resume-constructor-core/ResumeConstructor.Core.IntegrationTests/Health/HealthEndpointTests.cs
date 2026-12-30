using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.DAL.Persistence;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Health;

/// <summary>
/// Proofs of the health endpoint on the real host: the database is one of the checks, the status code and the
/// overall status follow the status and the tags of the registered health checks, and the body holds only
/// statuses and durations.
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

    /// <summary>
    /// The host as the product builds it, with no test service, reports a check named <c>database</c>, and on a
    /// migrated database file that check is <c>Healthy</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetHealth_RealHost_ReportsTheDatabaseCheckAsHealthy()
    {
        HealthResult result = await GetHealthAsync(testServices: null);

        result.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        ReadCheckStatus(body: result.Body, name: DatabaseCheckName).ShouldBe(expected: "Healthy");
    }

    /// <summary>
    /// A host whose database lacks a committed migration, here after the chain was migrated down to the empty
    /// database, answers 503 with the overall status <c>Unhealthy</c>: the database check is critical.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetHealth_DatabaseNotMigrated_Returns503Unhealthy()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();
        await MigrateDownAsync(factory: factory);

        HealthResult result = await ReadHealthAsync(client: client);

        result.StatusCode.ShouldBe(expected: HttpStatusCode.ServiceUnavailable, customMessage: result.Body);
        result.Status.ShouldBe(expected: "Unhealthy");
        ReadCheckStatus(body: result.Body, name: DatabaseCheckName).ShouldBe(expected: "Unhealthy");
    }

    /// <summary>
    /// A check that reports <c>Unhealthy</c> and is tagged <c>non-critical</c> keeps the answer at 200 with the
    /// overall status <c>Degraded</c>, and its own entry still says <c>Unhealthy</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetHealth_FailingNonCriticalCheck_Returns200Degraded()
    {
        HealthResult result = await GetHealthAsync(testServices: AddFailingNonCriticalCheck);

        result.StatusCode.ShouldBe(expected: HttpStatusCode.OK, customMessage: result.Body);
        result.Status.ShouldBe(expected: "Degraded");
        ReadCheckStatus(body: result.Body, name: SampleCheckName).ShouldBe(expected: "Unhealthy");
    }

    /// <summary>
    /// A check that reports <c>Unhealthy</c> and has neither tag counts as critical: the answer is 503 with the
    /// overall status <c>Unhealthy</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetHealth_FailingCheckWithNoTag_Returns503Unhealthy()
    {
        HealthResult result = await GetHealthAsync(testServices: AddFailingUntaggedCheck);

        result.StatusCode.ShouldBe(expected: HttpStatusCode.ServiceUnavailable, customMessage: result.Body);
        result.Status.ShouldBe(expected: "Unhealthy");
    }

    /// <summary>
    /// A check that reports <c>Unhealthy</c> and has both tags counts as critical: the answer is 503 with the
    /// overall status <c>Unhealthy</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetHealth_FailingCheckWithBothTags_Returns503Unhealthy()
    {
        HealthResult result = await GetHealthAsync(testServices: AddFailingCheckWithBothTags);

        result.StatusCode.ShouldBe(expected: HttpStatusCode.ServiceUnavailable, customMessage: result.Body);
        result.Status.ShouldBe(expected: "Unhealthy");
    }

    /// <summary>
    /// The body of a host with a failing check keeps its shape: the overall status, the total duration and one
    /// entry per check with its own status and duration. It holds no description, no exception text, no data of
    /// the check, no path and no tag.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetHealth_FailingCheck_SendsOnlyStatusesAndDurations()
    {
        await using var factory = new ResumeApiFactory(testServices: AddFailingNonCriticalCheck);
        using HttpClient client = factory.CreateClient();
        string databaseFileName = Path.GetFileName(
                path: factory.Services.GetRequiredService<DatabaseFile>().FullPath);

        HealthResult result = await ReadHealthAsync(client: client);

        using var document = JsonDocument.Parse(json: result.Body);
        JsonElement checks = document.RootElement.GetProperty(propertyName: "checks");
        MemberNames(element: document.RootElement).ShouldBe(
                expected: ["status", "totalDurationMs", "checks"],
                comparer: StringComparer.Ordinal,
                ignoreOrder: true,
                customMessage: result.Body);
        MemberNames(element: checks).ShouldBe(
                expected: [DatabaseCheckName, SampleCheckName],
                comparer: StringComparer.Ordinal,
                ignoreOrder: true,
                customMessage: result.Body);
        foreach (JsonProperty check in checks.EnumerateObject())
        {
            MemberNames(element: check.Value).ShouldBe(
                    expected: ["status", "durationMs"],
                    comparer: StringComparer.Ordinal,
                    ignoreOrder: true,
                    customMessage: result.Body);
        }

        result.Body.ShouldNotContain(expected: SecretDescription, caseSensitivity: Case.Insensitive);
        result.Body.ShouldNotContain(expected: SecretExceptionText, caseSensitivity: Case.Insensitive);
        result.Body.ShouldNotContain(expected: SecretFolder, caseSensitivity: Case.Insensitive);
        result.Body.ShouldNotContain(expected: databaseFileName, caseSensitivity: Case.Insensitive);
        result.Body.ShouldNotContain(expected: "Exception", caseSensitivity: Case.Insensitive);
        result.Body.ShouldNotContain(expected: CriticalTag, caseSensitivity: Case.Insensitive);
    }

    /// <summary>
    /// Every health check that the product host registers has exactly one of the tags <c>critical</c> and
    /// <c>non-critical</c>, and the check named <c>database</c> is among them.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task HealthChecks_OfTheProductHost_CarryExactlyOneOfTheTwoTags()
    {
        await using var factory = new ResumeApiFactory();

        ICollection<HealthCheckRegistration> registrations = factory.Services
                .GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;

        registrations.Select(selector: registration => registration.Name)
                .ShouldContain(expected: DatabaseCheckName, comparer: StringComparer.Ordinal);
        foreach (HealthCheckRegistration registration in registrations)
        {
            registration.Tags.Count(predicate: tag => tag is CriticalTag or NonCriticalTag)
                    .ShouldBe(expected: 1, customMessage: registration.Name);
        }
    }

    private const string DatabaseCheckName = "database";
    private const string SampleCheckName = "sample";
    private const string CriticalTag = "critical";
    private const string NonCriticalTag = "non-critical";
    private const string SecretDescription = "SECRET-CHECK-DESCRIPTION";
    private const string SecretExceptionText = "SECRET-CHECK-FAILURE-TEXT";
    private const string SecretFolder = "secret-folder";

    private static async Task<HealthResult> GetHealthAsync(Action<IServiceCollection>? testServices)
    {
        await using var factory = new ResumeApiFactory(testServices: testServices);
        using HttpClient client = factory.CreateClient();

        return await ReadHealthAsync(client: client);
    }

    private static async Task<HealthResult> ReadHealthAsync(HttpClient client)
    {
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

    private static string? ReadCheckStatus(string body, string name)
    {
        using var document = JsonDocument.Parse(json: body);
        JsonElement checks = document.RootElement.GetProperty(propertyName: "checks");
        return checks.TryGetProperty(propertyName: name, value: out JsonElement check)
                ? check.GetProperty(propertyName: "status").GetString()
                : null;
    }

    private static string[] MemberNames(JsonElement element)
    {
        return [.. element.EnumerateObject().Select(selector: member => member.Name)];
    }

    private static async Task MigrateDownAsync(ResumeApiFactory factory)
    {
        IDbContextFactory<ResumeDbContext> contexts =
                factory.Services.GetRequiredService<IDbContextFactory<ResumeDbContext>>();
        await using ResumeDbContext context = await contexts.CreateDbContextAsync(
                cancellationToken: TestContext.Current.CancellationToken);
        await context.GetService<IMigrator>().MigrateAsync(
                targetMigration: Migration.InitialDatabase,
                cancellationToken: TestContext.Current.CancellationToken);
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

    private static void AddFailingNonCriticalCheck(IServiceCollection services)
    {
        AddFailingCheck(services: services, tags: [NonCriticalTag]);
    }

    private static void AddFailingUntaggedCheck(IServiceCollection services)
    {
        AddFailingCheck(services: services, tags: []);
    }

    private static void AddFailingCheckWithBothTags(IServiceCollection services)
    {
        AddFailingCheck(services: services, tags: [CriticalTag, NonCriticalTag]);
    }

    private static void AddFailingCheck(IServiceCollection services, string[] tags)
    {
        services.AddHealthChecks().AddCheck(name: SampleCheckName, check: FailWithSecrets, tags: tags);
    }

    private static HealthCheckResult FailWithSecrets()
    {
        return HealthCheckResult.Unhealthy(
                description: SecretDescription,
                exception: new InvalidOperationException(message: SecretExceptionText),
                data: new Dictionary<string, object>(comparer: StringComparer.Ordinal)
                {
                    ["path"] = $"/srv/{SecretFolder}/resume-constructor.db",
                });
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
