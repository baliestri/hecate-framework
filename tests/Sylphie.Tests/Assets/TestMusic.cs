// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Sylphie.Tests.Assets;

/// <summary>Music of the tests: tones that last one second.</summary>
internal static class TestMusic {
  /// <summary>Tone of 400 Hz, with 0.5 at the left and 0.25 at the right.</summary>
  public static MusicData Low { get; } = MusicLoader.Load(GetPath("low"));

  /// <summary>Tone of 1200 Hz, with 0.5 at both sides.</summary>
  public static MusicData High { get; } = MusicLoader.Load(GetPath("high"));

  public static string GetPath(string name)
    => Path.Combine(AppContext.BaseDirectory, "Music", $"{name}.ogg");

  /// <summary>Returns how strong a tone is in one side of a mix, whatever else is there.</summary>
  /// <param name="samples">Whole periods of the tone, such as 10 ms.</param>
  /// <param name="hertz">Pitch of the tone.</param>
  /// <param name="side">0 for the left and 1 for the right.</param>
  public static float Measure(ReadOnlySpan<float> samples, int hertz, int side = 0) {
    var (sines, cosines) = (0f, 0f);
    for (var frame = 0; frame < samples.Length / 2; frame++) {
      var (sine, cosine) = MathF.SinCos(MathF.Tau * hertz * frame / SoundData.SAMPLE_RATE);
      sines += samples[frame * 2 + side] * sine;
      cosines += samples[frame * 2 + side] * cosine;
    }

    return MathF.Sqrt(sines * sines + cosines * cosines) * 4 / samples.Length;
  }
}
