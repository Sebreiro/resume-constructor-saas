using System;

namespace ResumeConstructor.Core.API.Protection;

/// <summary>
/// The numbers of one limit: how many requests one client address may send in one window. The setters are
/// private; the binder writes them.
/// </summary>
internal sealed class RateLimitEntryOptions
{
    /// <summary>Gets how many requests one client address may send in one window.</summary>
    public int PermitLimit { get; private set; }

    /// <summary>Gets the length of the window in which the requests are counted.</summary>
    public TimeSpan Window { get; private set; }
}
