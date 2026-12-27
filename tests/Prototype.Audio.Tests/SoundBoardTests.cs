// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;
using Sylphie.Audio;

namespace Prototype.Audio.Tests;

public sealed class SoundBoardTests {
  private readonly SoundBoard _board = new();

  [Theory]
  [InlineData(Sample.Pluck)]
  [InlineData(Sample.Knock)]
  [InlineData(Sample.Bell)]
  [InlineData(Sample.Sweep)]
  public void EachSoundIsHeardUntilItEnds(Sample sample) {
    _board.Play(sample);
    Assert.Equal(1, _board.Playing);
    Assert.InRange(ReadPeak(3), 0.6f, 0.8f);
    Assert.Equal(0, _board.Playing);
  }

  [Fact]
  public void TheSweepGoesFromTheLeftToTheRight() {
    _board.Play(Sample.Sweep);
    var samples = Read(1.5f);
    var (start, end) = (samples[..(samples.Length / 3)], samples[(samples.Length * 2 / 3)..]);
    Assert.True(GetEnergy(start, 0) > GetEnergy(start, 1) * 2);
    Assert.True(GetEnergy(end, 1) > GetEnergy(end, 0) * 2);
  }

  [Fact]
  public void ManySoundsFillEveryPlace() {
    _board.PlayMany();
    var peak = ReadPeak(0.1f);
    Assert.Equal(AudioMixer.MAXIMUM_VOICES, _board.Playing);
    Assert.InRange(peak, 0.4f, 0.8f);
  }

  [Fact]
  public void StopFadesEverything() {
    _board.Play(Sample.Bell);
    _board.Play(Sample.Bell);
    Read(0.1f);
    _board.Stop();
    Read(0.4f);
    Assert.Equal(2, _board.Playing);
    Read(0.2f);
    Assert.Equal(0, _board.Playing);
  }

  [Fact]
  public void EachSoundFollowsItsGroup() {
    _board.Effects.Volume = 0;
    _board.Play(Sample.Pluck);
    Assert.Equal(0, ReadPeak(0.1f));
    _board.Click();
    Assert.InRange(ReadPeak(0.1f), 0.6f, 0.8f);
    _board.Interface.Volume = 0;
    _board.Click();
    // The volume takes a moment to change only for what is already playing.
    Assert.Equal(0, ReadPeak(0.1f));
  }

  private float[] Read(float seconds) {
    var samples = new float[(int)(seconds * SoundData.SAMPLE_RATE) * 2];
    _board.Mixer.Read(samples);
    return samples;
  }

  private float ReadPeak(float seconds)
    => Read(seconds).Max(MathF.Abs);

  private static float GetEnergy(float[] samples, int side)
    => samples.Where((_, index) => index % 2 == side).Sum(sample => sample * sample);
}
