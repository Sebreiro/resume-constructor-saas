using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using ResumeConstructor.Core.API.Abstractions;
using ResumeConstructor.Core.IntegrationTests.Infrastructure;
using Shouldly;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.ServiceStatus;

/// <summary>
/// Proofs of the service status endpoint on the real host: the answer passes the HTTP layer, the application
/// layer and the data access layer, and comes from the host's own database file, and the body holds only the
/// readiness code.
/// </summary>
public sealed class ServiceStatusEndpointTests
{
    /// <summary>
    /// A host whose database file was made and migrated at its start answers 200 with a body that is exactly the
    /// readiness code <c>Ready</c>.
    /// </summary>
    /// <returns>A task that completes when the test has run.</returns>
    [Fact]
    public async Task GetServiceStatus_MigratedDatabase_Returns200Ready()
    {
        await using var factory = new ResumeApiFactory();
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(
                requestUri: ApiRoutes.ServiceStatus,
                cancellationToken: TestContext.Current.CancellationToken);
        string body = await response.Content.ReadAsStringAsync(
                cancellationToken: TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(expected: HttpStatusCode.OK);
        using var actual = JsonDocument.Parse(json: body);
        using var expected = JsonDocument.Parse(json: ReadyBody);
        JsonElement.DeepEquals(element1: actual.RootElement, element2: expected.RootElement)
                .ShouldBeTrue(customMessage: body);
    }

    private const string ReadyBody = """{"status":"Ready"}""";
}
