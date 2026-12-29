// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;
using Sylphie.Audio;

namespace Sylphie.Tests.Audio;

public sealed class AudioMixerTests {
  private readonly TestMixer _test = new();

  [Fact]
  public void IsSilentWithoutSounds()
    => Assert.All(_test.Read(100), sample => Assert.Equal(0, sample));

  [Fact]
  public void MonoGoesToBothSides() {
    _test.Play(new SoundData(1, [0.1f, -0.2f, 0.3f]));
    Assert.Equal([0.1f, 0.1f, -0.2f, -0.2f, 0.3f, 0.3f, 0, 0], _test.Read(4));
  }

  [Fact]
  public void StereoKeepsItsSides() {
    _test.Play(new SoundData(2, [0.1f, -0.2f, 0.3f, -0.4f]));
    Assert.Equal([0.1f, -0.2f, 0.3f, -0.4f, 0, 0], _test.Read(3));
  }

  [Fact]
  public void SoundsContinueWhereTheLastReadStopped() {
    var sound = new SoundData(1, [.. Enumerable.Range(0, 1000).Select(index => index / 2000f)]);
    _test.Play(sound);
    float[] parts = [.. _test.Read(1), .. _test.Read(333), .. _test.Read(700)];
    var other = new TestMixer();
    other.Play(sound);
    Assert.Equal(other.Read(1034), parts);
  }

  [Fact]
  public void SoundsAddUp() {
    var sound = TestMixer.Constant(0.25f);
    _test.Play(sound);
    _test.Play(sound);
    _test.Play(TestMixer.Constant(-0.125f));
    Assert.All(_test.Read(10), sample => Assert.Equal(0.375f, sample));
  }

  [Fact]
  public void VolumesMultiplyFromTheFirstSample() {
    _test.Mixer.Volume = 0.5f;
    _test.Group.Volume = 0.5f;
    _test.Play(TestMixer.Constant(0.8f), 0.5f);
    Assert.All(_test.Read(10), sample => Assert.Equal(0.1f, sample, 6));
  }

  [Fact]
  public void AGroupDoesNotChangeTheOthers() {
    var other = _test.Mixer.AddGroup();
    _test.Mixer.Play(TestMixer.Constant(0.5f), other);
    _test.Play(TestMixer.Constant(0.25f));
    other.Volume = 0;
    Assert.Equal(0.25f, _test.ReadAfter(TestMixer.RAMP), 6);
  }

  [Theory]
  [InlineData("mixer")]
  [InlineData("group")]
  [InlineData("voice")]
  public void ChangesOfVolumeDoNotClick(string changed) {
    var voice = _test.Play(TestMixer.Constant(0.8f));
    _test.Read(10);
    switch (changed) {
      case "mixer": _test.Mixer.Volume = 0; break;
      case "group": _test.Group.Volume = 0; break;
      default: voice.Volume = 0; break;
    }

    AssertSmooth(0.8f, _test.Read(TestMixer.RAMP + 1), 0);
  }

  [Fact]
  public void AVolumeOfZeroKeepsTheSoundGoing() {
    var voice = _test.Play(TestMixer.Constant(0.5f), 0);
    Assert.Equal(0, _test.ReadAfter(100));
    voice.Volume = 1;
    Assert.Equal(0.5f, _test.ReadAfter(TestMixer.RAMP), 6);
  }

  [Theory]
  [InlineData(0.8f)]
  [InlineData(-0.8f)]
  public void KeepsWhatIsNotTooLoud(float value) {
    _test.Play(TestMixer.Constant(value));
    Assert.All(_test.Read(10), sample => Assert.Equal(value, sample));
  }

  [Fact]
  public void WhatIsTooLoudBendsAndNeverPassesOne() {
    var levels = new List<float>();
    foreach (var value in new[] { 0.8f, 0.85f, 0.9f, 1, 1.2f }) {
      var test = new TestMixer();
      test.Play(TestMixer.Constant(value));
      levels.Add(test.ReadAfter(0));
    }

    Assert.Equal(levels.Order(), levels);
    Assert.Equal(levels.Count, levels.Distinct().Count());
    // The curve starts with the slope of what comes before it, so nothing changes at once.
    Assert.InRange(levels[1], 0.845f, 0.85f);
    Assert.All(levels, level => Assert.InRange(level, 0.8f, 0.999f));
    for (var index = 0; index < 20; index++) _test.Play(TestMixer.Constant(-1));

    Assert.All(_test.Read(10), sample => Assert.InRange(sample, -1, -0.99f));
  }

  [Theory]
  [InlineData(-0.1f)]
  [InlineData(1.1f)]
  [InlineData(float.NaN)]
  public void RefusesInvalidVolumes(float volume) {
    var voice = _test.Play(TestMixer.Constant(1));
    Assert.Throws<ArgumentOutOfRangeException>(() => _test.Mixer.Volume = volume);
    Assert.Throws<ArgumentOutOfRangeException>(() => _test.Group.Volume = volume);
    Assert.Throws<ArgumentOutOfRangeException>(() => voice.Volume = volume);
    Assert.Throws<ArgumentOutOfRangeException>(() => _test.Play(TestMixer.Constant(1), volume));
    Assert.Equal((1, 1, 1), (_test.Mixer.Volume, _test.Group.Volume, voice.Volume));
  }

  [Fact]
  public void RefusesTheGroupOfAnotherMixer()
    => Assert.Throws<ArgumentException>(() => _test.Mixer.Play(TestMixer.Constant(1), new AudioMixer().AddGroup()));

  [Theory]
  [InlineData(0, 2)]
  [InlineData(3, 3)]
  [InlineData(2, 3)]
  [InlineData(1, 0)]
  public void RefusesSoundsThatCannotPlay(int channels, int length)
    => Assert.Throws<ArgumentException>(() => _test.Play(new SoundData(channels, new float[length])));

  [Fact]
  public void RefusesHalfAFrame()
    => Assert.Throws<ArgumentException>(() => _test.Mixer.Read(new float[3]));

  /// <summary>Checks that a mix goes from one level to another in small steps.</summary>
  internal static void AssertSmooth(float from, float[] samples, float to) {
    var previous = from;
    foreach (var sample in samples.Where((_, index) => index % 2 == 0)) {
      Assert.InRange(MathF.Abs(sample - previous), 0, 0.01f);
      previous = sample;
    }

    Assert.Equal(to, previous, 6);
  }
}
