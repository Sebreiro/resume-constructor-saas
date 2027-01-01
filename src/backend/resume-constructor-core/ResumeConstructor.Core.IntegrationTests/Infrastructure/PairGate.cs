using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// A gate for two calls: the first call waits until the second arrives, or until ten seconds are over, and every
/// later call passes at once. So a test makes two requests meet at one moment of their work.
/// </summary>
internal sealed class PairGate
{
    /// <summary>Passes the gate, after a wait for the other call.</summary>
    /// <returns>A task that completes when the call may go on.</returns>
    internal async Task PassAsync()
    {
        if (Interlocked.Increment(location: ref _arrived) >= Pair)
        {
            _ = _open.TrySetResult();
        }

        await _open.Task.WaitAsync(
                timeout: _timeout,
                cancellationToken: TestContext.Current.CancellationToken);
    }

    private const int Pair = 2;

    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(seconds: 10);

    private readonly TaskCompletionSource _open = new(
            creationOptions: TaskCreationOptions.RunContinuationsAsynchronously);

    private int _arrived;
}
