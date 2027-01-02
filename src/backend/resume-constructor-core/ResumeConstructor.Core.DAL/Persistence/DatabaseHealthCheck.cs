using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ResumeConstructor.Core.DAL.Abstractions.Persistence;

namespace ResumeConstructor.Core.DAL.Persistence;

/// <summary>
/// The health check of the database. It asks the reader that the service status route asks, so both give the
/// same answer: <c>Healthy</c> when the database file opens and holds every committed migration and no other, and
/// <c>Unhealthy</c> otherwise. The result has no description, no exception and no data, so nothing about the
/// database can leave the server through the health report.
/// </summary>
internal sealed class DatabaseHealthCheck : IHealthCheck
{
    /// <summary>Initializes a new instance of the <see cref="DatabaseHealthCheck"/> class.</summary>
    /// <param name="reader">The reader that tells whether the database can be used.</param>
    public DatabaseHealthCheck(IDatabaseStatusReader reader)
    {
        _reader = reader;
    }

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
    {
        bool isReady = await _reader.IsReadyAsync(cancellationToken: cancellationToken);
        return isReady ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
    }

    /// <summary>The name of the check in the health report.</summary>
    internal const string Name = "database";

    /// <summary>
    /// The tag of the check. The service cannot work without its database, so a failing check makes the health
    /// endpoint answer <c>Unhealthy</c>.
    /// </summary>
    internal const string Tag = "critical";

    private readonly IDatabaseStatusReader _reader;
}
