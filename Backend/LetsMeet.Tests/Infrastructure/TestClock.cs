using System.Collections.Concurrent;

namespace LetsMeet.Tests.Infrastructure;

/// <summary>A clock that moves only when the test says so.</summary>
public sealed class TestClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    /// <summary>
    /// How long the application was ready to wait, for every wait that goes through its clock. A test reads this and does not measure the time,
    /// because a busy computer is slow without any wait.
    /// </summary>
    public ConcurrentQueue<TimeSpan> Waits { get; } = new();

    public override DateTimeOffset GetUtcNow() => Now;

    public override long GetTimestamp() => Now.Ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <summary>The wait itself takes real time, so nobody has to move the clock to end it.</summary>
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        Waits.Enqueue(dueTime);
        return base.CreateTimer(callback, state, dueTime, period);
    }
}
