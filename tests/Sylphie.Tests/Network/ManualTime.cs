// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Tests.Network;

/// <summary>Time that only passes when a test says so, whatever the computer is doing meanwhile.</summary>
internal sealed class ManualTime : TimeProvider {
  private readonly Lock _lock = new();
  private readonly List<ManualTimer> _timers = [];
  private TimeSpan _now;

  public override long TimestampFrequency => TimeSpan.TicksPerSecond;

  /// <summary>Counts the timers that would fire after exactly this time.</summary>
  public int CountDueIn(TimeSpan time) {
    lock (_lock) { return _timers.Count(timer => timer.Due == _now + time); }
  }

  /// <summary>Lets time pass, and fires what is due in this thread.</summary>
  public void Advance(TimeSpan time) {
    ManualTimer[] due;
    lock (_lock) {
      _now += time;
      due = [.. _timers.Where(timer => timer.Due <= _now)];
      foreach (var timer in due) timer.Due = timer.Period is { } period ? _now + period : null;
    }

    foreach (var timer in due) timer.Fire();
  }

  public override long GetTimestamp() {
    lock (_lock) { return _now.Ticks; }
  }

  public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) {
    var timer = new ManualTimer(this, () => callback(state));
    lock (_lock) { _timers.Add(timer); }

    timer.Change(dueTime, period);
    return timer;
  }

  private sealed class ManualTimer(ManualTime time, Action fire) : ITimer {
    public TimeSpan? Due { get; set; }
    public TimeSpan? Period { get; private set; }

    public bool Change(TimeSpan dueTime, TimeSpan period) {
      lock (time._lock) {
        Period = period > TimeSpan.Zero ? period : null;
        // Who asks for no wait is served below, and then waits for the period.
        var wait = dueTime == TimeSpan.Zero ? Period : dueTime;
        Due = wait > TimeSpan.Zero ? time._now + wait : null;
      }

      if (dueTime == TimeSpan.Zero) { Fire(); }

      return true;
    }

    public void Dispose() {
      lock (time._lock) { time._timers.Remove(this); }
    }

    public ValueTask DisposeAsync() {
      Dispose();
      return ValueTask.CompletedTask;
    }

    public void Fire()
      => fire();
  }
}
