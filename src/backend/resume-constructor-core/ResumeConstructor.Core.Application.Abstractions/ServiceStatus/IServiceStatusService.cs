using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Abstractions.ServiceStatus;

/// <summary>Tells whether the service can do its work.</summary>
public interface IServiceStatusService
{
    /// <summary>Reads the state of the service now. Nothing is cached, so each call asks the database.</summary>
    /// <param name="cancellationToken">A token that cancels the read.</param>
    /// <returns>A task whose result is the state of the service.</returns>
    Task<ServiceState> GetAsync(CancellationToken cancellationToken);
}
