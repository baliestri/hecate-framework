// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;

namespace Sylphie.Core;

/// <summary>Turns variable frame times into whole simulation ticks.</summary>
public sealed class FixedStepClock {
  private double _fraction;

  /// <summary>Starts at tick zero.</summary>
  public FixedStepClock(int ticksPerSecond) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ticksPerSecond);
    TicksPerSecond = ticksPerSecond;
  }

  /// <summary>Number of ticks in a second.</summary>
  [SuppressMessage("ReSharper", "MemberCanBePrivate.Global",
    Justification = "Public for the game, which turns ticks into seconds with it.")]
  public int TicksPerSecond { get; }

  /// <summary>Last complete tick.</summary>
  public long Tick { get; private set; }

  /// <summary>Current time in ticks, including the part of the next tick that already passed.</summary>
  public double Time => Tick + _fraction;

  /// <summary>Advances the clock and returns how many ticks were completed.</summary>
  public int Advance(double seconds) {
    ArgumentOutOfRangeException.ThrowIfNegative(seconds);
    _fraction += seconds * TicksPerSecond;
    var ticks = (int)_fraction;
    _fraction -= ticks;
    Tick += ticks;
    return ticks;
  }
}
