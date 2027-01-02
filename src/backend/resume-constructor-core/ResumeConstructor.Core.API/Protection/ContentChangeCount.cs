using System;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The count behind <see cref="ContentChangeLimit"/>: a fixed window for each account, with no queue and with the
/// numbers of the setting <c>RateLimits:ContentChange</c>. A change of the library and a change of a resume count
/// together, in the one window of the account. The host holds one instance and disposes it. The framework makes an
/// endpoint filter anew for each request, so a count the filter kept itself would start at zero each time.
/// </summary>
internal sealed class ContentChangeCount : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="ContentChangeCount"/> class.</summary>
    /// <param name="options">The numbers of the limits.</param>
    public ContentChangeCount(IOptions<RateLimitOptions> options)
    {
        _entry = options.Value.ContentChange;
        _limiter = PartitionedRateLimiter.Create<Guid, Guid>(partitioner: PartitionOf);
    }

    /// <summary>Stops the windows of every account.</summary>
    public void Dispose()
    {
        _limiter.Dispose();
    }

    /// <summary>Gets the window in which the changes of one account are counted.</summary>
    internal TimeSpan Window => _entry.Window;

    /// <summary>Counts one change for an account.</summary>
    /// <param name="accountId">The id of the account.</param>
    /// <returns>The lease, which says whether the account may make the change. The caller disposes it.</returns>
    internal RateLimitLease Take(Guid accountId)
    {
        return _limiter.AttemptAcquire(resource: accountId);
    }

    private readonly RateLimitEntryOptions _entry;
    private readonly PartitionedRateLimiter<Guid> _limiter;

    private RateLimitPartition<Guid> PartitionOf(Guid accountId)
    {
        return RateLimitPartition.GetFixedWindowLimiter(partitionKey: accountId, factory: FixedWindow);
    }

    private FixedWindowRateLimiterOptions FixedWindow(Guid accountId)
    {
        return new FixedWindowRateLimiterOptions
        {
            PermitLimit = _entry.PermitLimit,
            Window = _entry.Window,
            QueueLimit = 0,
        };
    }
}
