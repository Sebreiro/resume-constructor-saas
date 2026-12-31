using System;

namespace ResumeConstructor.Core.Application.Mail;

/// <summary>
/// The wait before the next try of an e-mail that could not be sent. The wait grows with every failed try, so a
/// mail service that is down is asked less and less often, and it never grows beyond one hour. The function is
/// pure: it reads no clock and no setting, and the caller gives the number of the try and the base delay.
/// </summary>
internal static class RetryDelay
{
    /// <summary>
    /// Gives the wait after a failed try: the base delay after the first try and twice the wait of the try
    /// before it after every later one, so the base delay times two to the power of the tries before this one.
    /// The answer is never above one hour, also for a base delay that is itself longer.
    /// </summary>
    /// <param name="attempts">The number of the try that just failed, one for the first try.</param>
    /// <param name="baseDelay">The wait after the first failed try.</param>
    /// <returns>The time to wait before the next try, at most one hour.</returns>
    internal static TimeSpan For(int attempts, TimeSpan baseDelay)
    {
        TimeSpan delay = baseDelay;
        for (int doubling = 1; doubling < attempts && delay < _longest; doubling++)
        {
            delay += delay;
        }

        return delay < _longest ? delay : _longest;
    }

    private static readonly TimeSpan _longest = TimeSpan.FromHours(hours: 1);
}
