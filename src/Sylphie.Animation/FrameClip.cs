// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;

namespace Sylphie.Animation;

/// <summary>Pictures that follow each other. It has no time of its own, so many things can play the same clip.</summary>
public sealed class FrameClip {
  private readonly float[] _ends;
  private readonly RectangleF[] _sources;

  /// <summary>Creates a clip with its own copy of the frames.</summary>
  /// <param name="frames">Frames, in the order in which they appear.</param>
  /// <param name="mode">What to show after the last one.</param>
  /// <exception cref="ArgumentException">There are no frames.</exception>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   A frame, or the sum of all of them, does not last a finite time above zero, or the mode does not exist.
  /// </exception>
  public FrameClip(ReadOnlySpan<ImageFrame> frames, PlaybackMode mode = PlaybackMode.Loop) {
    if (frames.IsEmpty) { throw new ArgumentException("A clip needs at least one frame.", nameof(frames)); }

    if (mode is not (PlaybackMode.Loop or PlaybackMode.Once)) {
      throw new ArgumentOutOfRangeException(nameof(mode), mode, "There is no such mode.");
    }

    Mode = mode;
    _ends = new float[frames.Length];
    _sources = new RectangleF[frames.Length];
    var end = 0f;
    for (var index = 0; index < frames.Length; index++) {
      var (source, seconds) = frames[index];
      end += seconds;
      if (seconds <= 0 ||
          !float.IsFinite(end)) {
        throw new ArgumentOutOfRangeException(nameof(frames), seconds, "A frame lasts a finite time above zero.");
      }

      _ends[index] = end;
      _sources[index] = source;
    }
  }

  /// <summary>What is shown after the last frame.</summary>
  public PlaybackMode Mode { get; }

  /// <summary>How long all the frames last.</summary>
  public float Seconds => _ends[^1];

  /// <summary>Returns the part of the image to show at a moment.</summary>
  /// <param name="seconds">Time since the start of the clip, which the game keeps. Zero starts it again.</param>
  /// <exception cref="ArgumentOutOfRangeException">The time is negative or is not finite.</exception>
  public RectangleF Sample(float seconds) {
    if (seconds is not (>= 0 and < float.PositiveInfinity)) {
      throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "The time is finite and not negative.");
    }

    var time = Mode is PlaybackMode.Loop ? seconds % Seconds : seconds;
    for (var index = 0; index < _ends.Length - 1; index++)
      if (time < _ends[index]) { return _sources[index]; }

    return _sources[^1];
  }
}
