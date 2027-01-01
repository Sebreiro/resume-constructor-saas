using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The host of a test factory during its start. The application starts itself on a thread of its own, and a host that
/// refuses to start is disposed at once. The factory asks that host for its services before it listens for the
/// outcome, so without a hold a fast refusal reaches the test as an <see cref="ObjectDisposedException"/> and not as
/// the error of the host. The application waits at a <see cref="StartHold"/>, and this host lets it go when the
/// factory listens.
/// </summary>
internal sealed class HeldHost : IHost
{
    /// <inheritdoc />
    public IServiceProvider Services => _host.Services;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        Task started = _host.StartAsync(cancellationToken: cancellationToken);
        _hold.Release();
        return started;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        return _host.StopAsync(cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _host.Dispose();
    }

    /// <summary>Initializes a new instance of the <see cref="HeldHost"/> class.</summary>
    /// <param name="host">The host of the factory, which waits for the start of the application.</param>
    /// <param name="hold">The hold at which the application waits.</param>
    internal HeldHost(IHost host, StartHold hold)
    {
        _host = host;
        _hold = hold;
    }

    private readonly IHost _host;
    private readonly StartHold _hold;
}
