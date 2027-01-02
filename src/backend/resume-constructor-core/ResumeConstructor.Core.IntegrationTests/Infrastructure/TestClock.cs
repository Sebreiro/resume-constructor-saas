using System;
using System.Threading;
using Microsoft.Extensions.DependencyInjection;

namespace ResumeConstructor.Core.IntegrationTests.Infrastructure;

/// <summary>
/// The clock of a test host: its current time is the time a test gave it and moves only when the test moves it.
/// A test puts it in place of the host's <see cref="TimeProvider"/> through the test services of the factory.
/// A timer or a time-out made through it runs in real time, unless the test made the clock without timers: then
/// none of them ever ends. A test that counts what a host does from its start takes such a clock, because a busy
/// machine can use up a time-out of the start, which changes what the host does next.
/// </summary>
internal sealed class TestClock : TimeProvider
{
    /// <summary>Gets the current time of the clock, in UTC.</summary>
    /// <returns>The time the test gave, moved by every call of <see cref="Advance"/>.</returns>
    public override DateTimeOffset GetUtcNow()
    {
        return new DateTimeOffset(ticks: Interlocked.Read(location: ref _utcTicks), offset: TimeSpan.Zero);
    }

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        return base.CreateTimer(
                callback: callback,
                state: state,
                dueTime: _timersRun ? dueTime : Timeout.InfiniteTimeSpan,
                period: _timersRun ? period : Timeout.InfiniteTimeSpan);
    }

    /// <summary>Initializes a new instance of the <see cref="TestClock"/> class.</summary>
    /// <param name="now">The current time of the clock.</param>
    /// <param name="timersRun">Whether the timers made through the clock run, in real time.</param>
    internal TestClock(DateTimeOffset now, bool timersRun = true)
    {
        _utcTicks = now.UtcTicks;
        _timersRun = timersRun;
    }

    /// <summary>Gives a test host a clock without timers that stands at the time of the call.</summary>
    /// <param name="services">The test services of the host.</param>
    internal static void AddWithoutTimers(IServiceCollection services)
    {
        services.AddSingleton<TimeProvider>(
                implementationInstance: new TestClock(now: System.GetUtcNow(), timersRun: false));
    }

    /// <summary>Moves the current time of the clock.</summary>
    /// <param name="by">The time to move the clock by.</param>
    internal void Advance(TimeSpan by)
    {
        Interlocked.Add(location1: ref _utcTicks, value: by.Ticks);
    }

    private readonly bool _timersRun;

    private long _utcTicks;
}
