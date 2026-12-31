using System;
using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The limit of the sign-in route per client address. Unlike the other three limits it counts in a sliding
/// window of <see cref="Segments"/> equal segments: a spent permit comes back when its segment leaves the window,
/// never all at once at the end of a window. So a client that used up its tries stays refused for at least the
/// window less one segment, which <see cref="RateLimitOptionsValidator"/> checks against the time an account
/// stays locked.
/// </summary>
internal sealed class SignInLimitPolicy : ClientAddressLimitPolicy
{
    /// <summary>Initializes a new instance of the <see cref="SignInLimitPolicy"/> class.</summary>
    /// <param name="options">The numbers of the four limits.</param>
    public SignInLimitPolicy(IOptions<RateLimitOptions> options)
            : base(entry: options.Value.SignIn)
    {
    }

    /// <summary>The name under which a route takes the limit.</summary>
    internal const string Name = "sign-in";

    /// <summary>
    /// The number of equal segments of the sliding window. The limiter and the check of the window at the start
    /// of the host both read it.
    /// </summary>
    internal const int Segments = 10;

    /// <summary>
    /// Tells how long after a request its spent permit comes back at the earliest: the window less one segment.
    /// </summary>
    /// <param name="window">The length of the sliding window.</param>
    /// <returns>The shortest time the limit holds a spent permit.</returns>
    internal static TimeSpan EarliestReturnOfAPermit(TimeSpan window)
    {
        return window - TimeSpan.FromTicks(value: window.Ticks / Segments);
    }

    /// <summary>
    /// Makes the partition of one client address with its limiter: a sliding window with the numbers of the
    /// entry, <see cref="Segments"/> segments and no queue.
    /// </summary>
    /// <param name="clientAddress">The client address, the key of the partition.</param>
    /// <returns>The partition of the client address.</returns>
    protected override RateLimitPartition<string> CreatePartition(string clientAddress)
    {
        return RateLimitPartition.GetSlidingWindowLimiter(partitionKey: clientAddress, factory: SlidingWindow);
    }

    private SlidingWindowRateLimiterOptions SlidingWindow(string clientAddress)
    {
        return new SlidingWindowRateLimiterOptions
        {
            PermitLimit = Entry.PermitLimit,
            Window = Entry.Window,
            SegmentsPerWindow = Segments,
            QueueLimit = 0,
        };
    }
}
