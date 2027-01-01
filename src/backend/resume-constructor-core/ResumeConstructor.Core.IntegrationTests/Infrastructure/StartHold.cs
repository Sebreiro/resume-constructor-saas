using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The lifetime of a test host: the host waits at it before anything of its start runs, until <see cref="HeldHost"/>
/// releases it. It takes the place of the console lifetime, which has no use in a test process.
/// </summary>
internal sealed class StartHold : IHostLifetime
{
    /// <inheritdoc />
    public Task WaitForStartAsync(CancellationToken cancellationToken)
    {
        return _released.Task.WaitAsync(cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <summary>Lets the host start.</summary>
    internal void Release()
    {
        _released.TrySetResult();
    }

    private readonly TaskCompletionSource _released = new(
            creationOptions: TaskCreationOptions.RunContinuationsAsynchronously);
}
