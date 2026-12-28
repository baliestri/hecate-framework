// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.CompilerServices;
using Sylphie.Assets;

namespace Sylphie.Audio;

/// <summary>Changes that take a moment, because a sound that changes at once clicks.</summary>
internal static class Ramp {
  /// <summary>Frames that a change of volume takes, at most.</summary>
  internal const int FRAMES = SoundData.SAMPLE_RATE / 100;

  /// <summary>Returns the volume of the next frame, on the way to a goal.</summary>
  internal static float Approach(float volume, float goal) {
    const float STEP = 1f / FRAMES;
    return volume < goal ? MathF.Min(volume + STEP, goal) : MathF.Max(volume - STEP, goal);
  }

  /// <summary>Returns the frames of a fade, which are never less than <see cref="FRAMES" />.</summary>
  /// <exception cref="ArgumentOutOfRangeException">The seconds are negative or are not a number.</exception>
  internal static int GetFrames(float seconds, [CallerArgumentExpression(nameof(seconds))] string? name = null) {
    if (!float.IsFinite(seconds)) { throw new ArgumentOutOfRangeException(name, seconds, "It must be a number."); }

    ArgumentOutOfRangeException.ThrowIfNegative(seconds, name);
    return (int)Math.Clamp((double)seconds * SoundData.SAMPLE_RATE, FRAMES, int.MaxValue);
  }
}
