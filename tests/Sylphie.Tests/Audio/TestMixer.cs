// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;
using Sylphie.Audio;

namespace Sylphie.Tests.Audio;

/// <summary>A mixer with one group, whose samples a test can read.</summary>
internal sealed class TestMixer {
  /// <summary>Frames that a change of volume takes, at most.</summary>
  public const int RAMP = SoundData.SAMPLE_RATE / 100;

  public TestMixer()
    => Group = Mixer.AddGroup();

  public AudioMixer Mixer { get; } = new();

  public AudioGroup Group { get; }

  /// <summary>Returns a mono sound that keeps the same value, so that its volume can be read from the mix.</summary>
  public static SoundData Constant(float value, int frames = SoundData.SAMPLE_RATE)
    => new(1, [.. Enumerable.Repeat(value, frames)]);

  public Voice Play(SoundData sound, float volume = 1)
    => Mixer.Play(sound, Group, new PlayOptions { Volume = volume });

  /// <summary>Returns the next frames, with the left and the right of each one.</summary>
  public float[] Read(int frames) {
    // What was here before must not appear in the mix.
    float[] samples = [.. Enumerable.Repeat(9f, frames * 2)];
    Mixer.Read(samples);
    return samples;
  }

  /// <summary>Returns the left of the frame that comes after some others.</summary>
  public float ReadAfter(int frames)
    => Read(frames + 1)[^2];

  /// <summary>
  ///   Returns the bytes that this thread allocates to read 20 blocks. A garbage collection that other tests cause can
  ///   add some to the count, but not every time, and what the mixer allocates is always there.
  /// </summary>
  public long MeasureAllocations() {
    var block = new float[RAMP * 2];
    var least = long.MaxValue;
    for (var attempt = 0; attempt < 5; attempt++) {
      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var index = 0; index < 20; index++) Mixer.Read(block);

      least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    return least;
  }
}
