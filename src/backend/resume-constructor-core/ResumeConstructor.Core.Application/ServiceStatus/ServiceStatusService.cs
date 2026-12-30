using System.Threading;
using System.Threading.Tasks;
using ResumeConstructor.Core.Application.Abstractions.ServiceStatus;
using ResumeConstructor.Core.DAL.Abstractions.Persistence;

namespace ResumeConstructor.Core.Application.ServiceStatus;

/// <summary>Tells the state of the service from what the data access layer reads in the database.</summary>
internal sealed class ServiceStatusService : IServiceStatusService
{
    /// <summary>Initializes a new instance of the <see cref="ServiceStatusService"/> class.</summary>
    /// <param name="databaseStatusReader">The reader that asks the database whether it can be used.</param>
    public ServiceStatusService(IDatabaseStatusReader databaseStatusReader)
    {
        _databaseStatusReader = databaseStatusReader;
    }

    /// <inheritdoc />
    public async Task<ServiceState> GetAsync(CancellationToken cancellationToken)
    {
        bool isDatabaseReady = await _databaseStatusReader.IsReadyAsync(cancellationToken: cancellationToken);
        return isDatabaseReady ? ServiceState.Ready : ServiceState.NotReady;
    }

    private readonly IDatabaseStatusReader _databaseStatusReader;
}
