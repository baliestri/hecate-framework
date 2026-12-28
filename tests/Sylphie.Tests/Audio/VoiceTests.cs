// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Sylphie.Tests.Audio;

public sealed class VoiceTests {
  private readonly TestMixer _test = new();

  [Fact]
  public void PlaysUntilItsLastSample() {
    var voice = _test.Play(TestMixer.Constant(0.5f, 10));
    Assert.True(voice.IsPlaying);
    _test.Read(9);
    Assert.True(voice.IsPlaying);
    _test.Read(1);
    Assert.False(voice.IsPlaying);
  }

  [Fact]
  public void TheSameSoundPlaysMoreThanOnce() {
    var sound = new SoundData(1, [0.1f, 0.2f]);
    _test.Play(sound);
    _test.Read(1);
    _test.Play(sound);
    Assert.Equal(0.3f, _test.ReadAfter(0), 6);
  }

  [Fact]
  public void StopsWithoutAClick() {
    var voice = _test.Play(TestMixer.Constant(0.8f));
    _test.Read(10);
    voice.Stop();
    AudioMixerTests.AssertSmooth(0.8f, _test.Read(TestMixer.RAMP + 1), 0);
    Assert.False(voice.IsPlaying);
  }

  [Fact]
  public void AFadeTakesItsTime() {
    var voice = _test.Play(TestMixer.Constant(0.8f));
    _test.Read(10);
    voice.Stop(0.5f);
    Assert.Equal(0.4f, _test.ReadAfter(SoundData.SAMPLE_RATE / 4), 3);
    Assert.True(voice.IsPlaying);
    _test.Read(SoundData.SAMPLE_RATE / 4);
    Assert.False(voice.IsPlaying);
    Assert.Equal(0, _test.ReadAfter(0));
  }

  [Fact]
  public void AFadeStartsFromTheVolumeOfTheSound() {
    var voice = _test.Play(TestMixer.Constant(0.8f), 0.5f);
    _test.Read(10);
    voice.Stop(0.5f);
    Assert.Equal(0.2f, _test.ReadAfter(SoundData.SAMPLE_RATE / 4), 3);
  }

  [Fact]
  public void AShorterFadeReplacesALongerOne() {
    var voice = _test.Play(TestMixer.Constant(0.8f));
    _test.Read(10);
    voice.Stop(10);
    _test.Read(10);
    voice.Stop();
    _test.Read(TestMixer.RAMP + 1);
    Assert.False(voice.IsPlaying);
  }

  [Fact]
  public void ALongerFadeDoesNotBringASoundBack() {
    var voice = _test.Play(TestMixer.Constant(0.8f));
    _test.Read(10);
    voice.Stop(0.1f);
    _test.Read(10);
    voice.Stop(10);
    _test.Read(SoundData.SAMPLE_RATE / 10);
    Assert.False(voice.IsPlaying);
  }

  [Fact]
  public void NothingChangesAfterTheEnd() {
    var voice = _test.Play(TestMixer.Constant(0.5f, 1));
    _test.Read(2);
    voice.Volume = 0.5f;
    voice.Stop(1);
    Assert.False(voice.IsPlaying);
    Assert.All(_test.Read(10), sample => Assert.Equal(0, sample));
  }

  [Fact]
  public void AStopBeforeTheFirstReadIsNotHeard() {
    var voice = _test.Play(TestMixer.Constant(0.8f));
    voice.Stop();
    Assert.All(_test.Read(10), sample => Assert.Equal(0, sample));
    Assert.False(voice.IsPlaying);
  }

  [Theory]
  [InlineData(-1)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void RefusesInvalidFades(float fade)
    => Assert.Throws<ArgumentOutOfRangeException>(() => _test.Play(TestMixer.Constant(1)).Stop(fade));
}
