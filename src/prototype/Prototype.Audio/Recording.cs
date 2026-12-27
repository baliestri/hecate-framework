// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Text;
using Sylphie.Assets;

namespace Prototype.Audio;

/// <summary>Plays a fixed sequence without a sound card, to compare the result before and after a change.</summary>
public static class Recording {
  /// <summary>Length of the sequence.</summary>
  public const int SECONDS = 8;

  private const int CHANNELS = 2;

  /// <summary>Samples in each block, which are 10 ms, as when a sound card asks for them.</summary>
  private const int BLOCK = SoundData.SAMPLE_RATE / 100 * CHANNELS;

  /// <summary>What happens in the sequence, and when, in seconds.</summary>
  private readonly static (float Time, Action<SoundBoard> Run)[] _steps = [
    (0, board => board.Play(Sample.Pluck)),
    (0.75f, board => board.Play(Sample.Knock)),
    (1, board => board.Play(Sample.Knock)),
    (1.5f, board => board.Play(Sample.Bell)),
    (2.5f, board => board.Play(Sample.Sweep)),
    // The volume changes while the bell and the wind are playing.
    (3, board => board.Effects.Volume = 0.25f),
    (3.5f, board => board.Effects.Volume = 1),
    (4.5f, board => board.PlayMany()),
    (5.5f, board => board.Stop()),
    (6.25f, board => board.Click())
  ];

  /// <summary>Returns the samples of the left and of the right, which take turns.</summary>
  public static float[] Play(SoundBoard board) {
    ArgumentNullException.ThrowIfNull(board);
    var samples = new float[SECONDS * SoundData.SAMPLE_RATE * CHANNELS];
    var next = 0;
    for (var start = 0; start < samples.Length; start += BLOCK) {
      var time = (float)start / CHANNELS / SoundData.SAMPLE_RATE;
      while (next < _steps.Length &&
             _steps[next].Time <= time) _steps[next++].Run(board);

      board.Mixer.Read(samples.AsSpan(start, BLOCK));
    }

    return samples;
  }

  /// <summary>Saves samples as a WAV file in stereo, with 16 bits.</summary>
  public static void Save(string path, ReadOnlySpan<float> samples) {
    const int SAMPLE_BYTES = sizeof(short);
    var size = samples.Length * SAMPLE_BYTES;
    using var writer = new BinaryWriter(File.Create(path), Encoding.ASCII);
    writer.Write("RIFF"u8);
    writer.Write(36 + size);
    writer.Write("WAVEfmt "u8);
    writer.Write(16);
    writer.Write((short)1);
    writer.Write((short)CHANNELS);
    writer.Write(SoundData.SAMPLE_RATE);
    writer.Write(SoundData.SAMPLE_RATE * CHANNELS * SAMPLE_BYTES);
    writer.Write((short)(CHANNELS * SAMPLE_BYTES));
    writer.Write((short)(SAMPLE_BYTES * 8));
    writer.Write("data"u8);
    writer.Write(size);
    foreach (var sample in samples)
      writer.Write((short)Math.Clamp(MathF.Round(sample * 32768), short.MinValue, short.MaxValue));
  }
}
