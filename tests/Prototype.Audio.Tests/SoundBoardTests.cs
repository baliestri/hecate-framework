// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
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

  [Fact]
  public void TheHumGoesOnUntilItIsTurnedOff() {
    _board.ToggleHum();
    Assert.True(_board.IsHumming);
    Assert.InRange(ReadPeak(5), 0.6f, 0.8f);
    Assert.Equal(1, _board.Playing);
    _board.ToggleHum();
    Assert.False(_board.IsHumming);
    Read(0.6f);
    Assert.Equal(0, _board.Playing);
  }

  [Fact]
  public void TheHumRepeatsWithoutAClick() {
    _board.ToggleHum();
    var once = GetLargestStep(Read(1.9f));
    Assert.InRange(GetLargestStep(Read(2.2f)), 0, once * 1.05f);
  }

  [Fact]
  public void StopEndsTheHumToo() {
    _board.ToggleHum();
    Read(0.1f);
    _board.Stop();
    Assert.False(_board.IsHumming);
    Read(0.6f);
    Assert.Equal(0, _board.Playing);
    _board.ToggleHum();
    Assert.True(_board.IsHumming);
  }

  [Fact]
  public void TheHumComesFromTheDisc() {
    _board.Disc = new Vector3(6, 0, 0);
    _board.ToggleHum();
    var right = Read(0.5f);
    Assert.True(GetEnergy(right, 1) > GetEnergy(right, 0) * 2);
    _board.Disc = new Vector3(-6, 0, 0);
    Read(0.1f);
    var left = Read(0.5f);
    Assert.True(GetEnergy(left, 0) > GetEnergy(left, 1) * 2);
    _board.Disc = new Vector3(Floor.LIMIT, 0, 0);
    Read(0.1f);
    Assert.Equal(0, ReadPeak(0.1f));
  }

  [Fact]
  public void TheEffectsComeFromTheDiscOnlyWhenAskedTo() {
    _board.Disc = new Vector3(Floor.LIMIT, 0, 0);
    _board.Play(Sample.Bell);
    Assert.InRange(ReadPeak(0.1f), 0.6f, 0.8f);
    // What is playing goes along.
    _board.IsPlaced = true;
    Read(0.1f);
    Assert.Equal(0, ReadPeak(0.1f));
    _board.Play(Sample.Bell);
    Assert.Equal(0, ReadPeak(0.1f));
    _board.Disc = Vector3.Zero;
    // By now, the bells are weaker.
    Read(0.1f);
    Assert.InRange(ReadPeak(0.1f), 0.1f, 1);
    _board.IsPlaced = false;
    _board.Disc = new Vector3(Floor.LIMIT, 0, 0);
    Read(0.1f);
    Assert.InRange(ReadPeak(0.1f), 0.1f, 1);
  }

  [Theory]
  [InlineData(Tune.Calm)]
  [InlineData(Tune.Lively)]
  public void EachMusicRepeatsWithoutAClick(Tune tune) {
    _board.PlayMusic(tune);
    Assert.Equal(tune, _board.Tune);
    Read(1);
    var once = Read(14);
    Assert.InRange(once.Max(MathF.Abs), 0.3f, 0.5f);
    // It has 16 seconds, so it turns here.
    var turn = Read(2);
    Assert.InRange(turn.Max(MathF.Abs), 0.1f, 0.5f);
    Assert.InRange(GetLargestStep(turn), 0, GetLargestStep(once) * 1.05f);
  }

  [Fact]
  public void TheMusicChangesInAMoment() {
    var other = new SoundBoard();
    _board.PlayMusic(Tune.Calm);
    other.PlayMusic(Tune.Lively);
    Read(2);
    _board.PlayMusic(Tune.Lively);
    Assert.Equal(Tune.Lively, _board.Tune);
    // Neither the change nor its end is silent.
    for (var step = 0; step < 8; step++) Assert.InRange(ReadPeak(0.25f), 0.05f, 0.7f);

    // It started from its beginning.
    other.Mixer.Read(new float[2 * SoundData.SAMPLE_RATE * 2]);
    var expected = new float[SoundData.SAMPLE_RATE];
    other.Mixer.Read(expected);
    Assert.Equal(expected, Read(0.5f));
  }

  [Fact]
  public void StopLeavesTheMusicAlone() {
    _board.PlayMusic(Tune.Calm);
    Read(2);
    _board.Stop();
    Read(1);
    Assert.InRange(ReadPeak(0.5f), 0.05f, 0.5f);
    Assert.Equal(Tune.Calm, _board.Tune);
    Assert.Equal(0, _board.Playing);
  }

  [Fact]
  public void TheMusicFadesWhenItStops() {
    _board.PlayMusic(Tune.Calm);
    Read(2);
    _board.StopMusic();
    Assert.Null(_board.Tune);
    Assert.InRange(ReadPeak(0.5f), 0.05f, 0.5f);
    Read(1.1f);
    Assert.Equal(0, ReadPeak(0.5f));
  }

  [Fact]
  public void TheMusicHasAVolumeOfItsOwn() {
    (_board.Effects.Volume, _board.Interface.Volume) = (0, 0);
    _board.PlayMusic(Tune.Lively);
    Read(2);
    Assert.InRange(ReadPeak(0.5f), 0.1f, 0.5f);
    _board.Mixer.Music.Volume = 0;
    Read(0.1f);
    Assert.Equal(0, ReadPeak(0.5f));
  }

  private float[] Read(float seconds) {
    var samples = new float[(int)(seconds * SoundData.SAMPLE_RATE) * 2];
    _board.Mixer.Read(samples);
    return samples;
  }

  private float ReadPeak(float seconds)
    => Read(seconds).Max(MathF.Abs);

  /// <summary>Returns the largest difference between a sample of the left and the next one.</summary>
  private static float GetLargestStep(float[] samples)
    => Enumerable.Range(0, samples.Length / 2 - 1)
      .Max(frame => MathF.Abs(samples[frame * 2 + 2] - samples[frame * 2]));

  private static float GetEnergy(float[] samples, int side)
    => samples.Where((_, index) => index % 2 == side).Sum(sample => sample * sample);
}
