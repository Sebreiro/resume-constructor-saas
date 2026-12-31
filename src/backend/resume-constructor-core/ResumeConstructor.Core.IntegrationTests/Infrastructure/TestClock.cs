using System;
using System.Threading;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The clock of a test host: its current time is the time a test gave it and moves only when the test moves it.
/// A test puts it in place of the host's <see cref="TimeProvider"/> through the test services of the factory. It
/// overrides the current time and nothing else, so a timer or a time-out made through it runs in real time.
/// </summary>
internal sealed class TestClock : TimeProvider
{
    /// <summary>Gets the current time of the clock, in UTC.</summary>
    /// <returns>The time the test gave, moved by every call of <see cref="Advance"/>.</returns>
    public override DateTimeOffset GetUtcNow()
    {
        return new DateTimeOffset(ticks: Interlocked.Read(location: ref _utcTicks), offset: TimeSpan.Zero);
    }

    /// <summary>Initializes a new instance of the <see cref="TestClock"/> class.</summary>
    /// <param name="now">The current time of the clock.</param>
    internal TestClock(DateTimeOffset now)
    {
        _utcTicks = now.UtcTicks;
    }

    /// <summary>Moves the current time of the clock.</summary>
    /// <param name="by">The time to move the clock by.</param>
    internal void Advance(TimeSpan by)
    {
        Interlocked.Add(location1: ref _utcTicks, value: by.Ticks);
    }

    private long _utcTicks;
}
