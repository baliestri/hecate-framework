// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.Audio;

/// <summary>How a sound plays.</summary>
public sealed record PlayOptions {
  internal static PlayOptions Default { get; } = new();

  /// <summary>Volume at the start, from 0 to 1. <see cref="Voice.Volume" /> changes it later.</summary>
  public float Volume { get; init => field = Audio.Volume.Check(value); } = 1;

  /// <summary>Whether it starts again when it ends, until <see cref="Voice.Stop" />.</summary>
  public bool IsLooping { get; init; }

  /// <summary>
  ///   Where the sound is, in meters, or null to play the same everywhere. <see cref="Voice.Position" /> changes it
  ///   later.
  /// </summary>
  public Vector3? Position { get; init => field = value is { } place ? Place.Check(place, nameof(value)) : null; }

  /// <summary>Meters from which a sound with a position is not heard anymore.</summary>
  public float Radius {
    get;
    init
      => field = value > 0 && float.IsFinite(value)
        ? value
        : throw new ArgumentOutOfRangeException(nameof(value), value, "A radius must be more than 0.");
  } = 10;
}
