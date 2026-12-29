// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.Particles;

/// <summary>
///   Describes particles with data alone: how many are born, how they move, and how they change with age. It never
///   changes, so many emitters can share one.
/// </summary>
/// <remarks>Every number is checked when the effect is created. None of them can be infinite or not a number.</remarks>
public sealed record ParticleEffect {
  /// <summary>Most particles alive at the same time. When there is no place, the new ones are not born.</summary>
  public required int Capacity {
    get;
    init => field = Check.AtLeast(1, value, nameof(Capacity));
  }

  /// <summary>Seconds that each particle lives, above zero.</summary>
  public required FloatRange Lifetime {
    get;
    init
    {
      Check.Positive(value.Minimum, nameof(Lifetime));
      field = value;
    }
  }

  /// <summary>Particles born together when the emitter starts to play.</summary>
  public int Burst {
    get;
    init => field = Check.AtLeast(0, value, nameof(Burst));
  }

  /// <summary>Particles born in each second, one by one.</summary>
  public float Rate {
    get;
    init => field = Check.NotNegative(value, nameof(Rate));
  }

  /// <summary>Seconds that <see cref="Rate" /> lasts, or null to go on until the emitter is stopped.</summary>
  public float? Duration {
    get;
    init => field = value is { } seconds ? Check.NotNegative(seconds, nameof(Duration)) : null;
  }

  /// <summary>Where they are born, and to where they go.</summary>
  public EmitterShape Shape { get; init; }

  /// <summary>Whether the ones that are alive follow the emitter, instead of staying in the world.</summary>
  public bool IsLocal { get; init; }

  /// <summary>Meters per second in the direction that each one is born with.</summary>
  public FloatRange Speed { get; init; }

  /// <summary>Multiplies <see cref="Speed" /> as they age.</summary>
  public Curve SpeedOverLife { get; init; } = new(1);

  /// <summary>
  ///   Meters per second squared, along the axes of the world even when the emitter is turned, such as (0, -9.8, 0) for
  ///   what falls.
  /// </summary>
  public Vector3 Acceleration {
    get;
    init => field = Check.Finite(value, nameof(Acceleration));
  }

  /// <summary>Height in meters.</summary>
  public FloatRange Size {
    get;
    init
    {
      Check.NotNegative(value.Minimum, nameof(Size));
      field = value;
    }
  } = new(1);

  /// <summary>Multiplies <see cref="Size" /> as they age.</summary>
  public Curve SizeOverLife { get; init; } = new(1);

  /// <summary>Width divided by the height, above zero. A small one makes a line, such as a drop of rain.</summary>
  public float Aspect {
    get;
    init => field = Check.Positive(value, nameof(Aspect));
  } = 1;

  /// <summary>Radians that each one starts turned on the screen, counterclockwise.</summary>
  public FloatRange Rotation { get; init; }

  /// <summary>Radians that each one turns in a second.</summary>
  public FloatRange Spin { get; init; }

  /// <summary>Multiplies <see cref="Spin" /> as they age.</summary>
  public Curve SpinOverLife { get; init; } = new(1);

  /// <summary>Linear color as they age, which multiplies the one of the image.</summary>
  public ColorCurve Color { get; init; } = new(Vector3.One);

  /// <summary>Opacity as they age, from 0 to 1.</summary>
  public Curve Opacity { get; init; } = new(1);

  /// <summary>Light of their own as they age, which is added to the one that they receive. Above one, they glow.</summary>
  public Curve Emission { get; init; } = new(0);

  /// <summary>What lights them.</summary>
  public ParticleLighting Lighting { get; init; }

  /// <summary>Whether they add their color to what is behind them, such as fire, instead of covering it.</summary>
  public bool IsAdditive { get; init; }

  /// <summary>Part of the image to show, from (0, 0) at the top left to (1, 1) at the bottom right.</summary>
  public RectangleF Source { get; init; } = new(0, 0, 1, 1);
}
