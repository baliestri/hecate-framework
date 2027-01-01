// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Liquids;

/// <summary>How fast a river runs, and how far it already went.</summary>
public sealed class RiverFlow {
  /// <summary>Meters per second that the speed changes in a second.</summary>
  private const float ACCELERATION = 1;

  /// <summary>Starts a river that is already running.</summary>
  /// <param name="speed">Meters per second.</param>
  /// <param name="shift">Meters that it already went.</param>
  public RiverFlow(float speed, double shift) {
    Speed = Current = speed;
    Shift = shift;
  }

  /// <summary>Meters per second that it goes to, unless it is stopped.</summary>
  public float Speed { get; set; }

  /// <summary>Whether it goes to no speed at all.</summary>
  public bool IsStopped { get; set; }

  /// <summary>Meters per second of now.</summary>
  public float Current { get; private set; }

  /// <summary>Meters that it went since the start.</summary>
  public double Shift { get; private set; }

  /// <summary>Advances the time.</summary>
  public void Update(float seconds) {
    var change = (IsStopped ? 0 : Speed) - Current;
    var speed = Current + Math.Clamp(change, -ACCELERATION * seconds, ACCELERATION * seconds);
    // What a liquid has to receive is how far it went. The time multiplied by the speed would jump when the speed changes.
    Shift += (Current + speed) / 2d * seconds;
    Current = speed;
  }
}
