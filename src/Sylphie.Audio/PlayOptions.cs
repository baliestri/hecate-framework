// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Audio;

/// <summary>How a sound plays.</summary>
public sealed record PlayOptions {
  internal static PlayOptions Default { get; } = new();

  /// <summary>Volume at the start, from 0 to 1. <see cref="Voice.Volume" /> changes it later.</summary>
  public float Volume { get; init => field = Audio.Volume.Check(value); } = 1;

  /// <summary>Whether it starts again when it ends, until <see cref="Voice.Stop" />.</summary>
  public bool IsLooping { get; init; }
}
