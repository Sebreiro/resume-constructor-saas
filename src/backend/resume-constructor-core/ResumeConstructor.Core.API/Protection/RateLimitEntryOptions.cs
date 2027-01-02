using System;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The numbers of one limit: how many requests may come in one window. Each limit says whose requests it counts:
/// those of one client address, or those of one account. The setters are private; the binder writes them.
/// </summary>
internal sealed class RateLimitEntryOptions
{
    /// <summary>Gets how many requests may come in one window.</summary>
    public int PermitLimit { get; private set; }

    /// <summary>Gets the length of the window in which the requests are counted.</summary>
    public TimeSpan Window { get; private set; }
}
