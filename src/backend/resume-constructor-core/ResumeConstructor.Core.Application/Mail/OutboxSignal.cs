using System;
using System.Threading;
using System.Threading.Tasks;

namespace ResumeConstructor.Core.Application.Mail;

/// <summary>
/// The signal inside the process between a use case and the mail worker. A use case that queued an e-mail
/// notifies the signal after the row is stored, and the worker, which waits on the signal, runs a pass at once
/// instead of at its next poll. The signal says only that something was queued: it holds no row, no account and
/// no address, and the worker finds the rows in the queue. A notification that comes before a wait is kept, and
/// several count as one. One signal serves the whole host, and it may be notified from any thread.
/// </summary>
internal sealed class OutboxSignal
{
    /// <summary>Initializes a new instance of the <see cref="OutboxSignal"/> class.</summary>
    /// <param name="timeProvider">The clock that the time-out of a wait runs on.</param>
    public OutboxSignal(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Says that an e-mail was queued. A wait that is running ends, and when none is running the next wait ends
    /// at once. A caller notifies after its row is stored, so the pass that follows the wait finds the row.
    /// </summary>
    internal void Notify()
    {
        _ = Volatile.Read(location: ref _notified).TrySetResult();
    }

    /// <summary>
    /// Waits for a notification, at most for the given time. A notification that came since the last wait ended
    /// ends this wait at once, and the wait uses it up. The time-out runs on the clock of the host.
    /// </summary>
    /// <param name="timeout">The longest time to wait.</param>
    /// <param name="cancellationToken">A token that cancels the wait; a cancelled wait throws.</param>
    /// <returns>
    /// A task whose result is true when a notification ended the wait, and false when the time-out did.
    /// </returns>
    internal async Task<bool> WaitAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        TaskCompletionSource current = Volatile.Read(location: ref _notified);
        try
        {
            await current.Task.WaitAsync(
                    timeout: timeout,
                    timeProvider: _timeProvider,
                    cancellationToken: cancellationToken);
        }
        catch (TimeoutException)
        {
            return false;
        }

        _ = Interlocked.CompareExchange(location1: ref _notified, value: NewSource(), comparand: current);
        return true;
    }

    private readonly TimeProvider _timeProvider;
    private TaskCompletionSource _notified = NewSource();

    private static TaskCompletionSource NewSource()
    {
        return new TaskCompletionSource(creationOptions: TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
