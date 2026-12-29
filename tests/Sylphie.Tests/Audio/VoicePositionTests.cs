// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;
using Sylphie.Audio;

namespace Sylphie.Tests.Audio;

public sealed class VoicePositionTests {
  private const float RADIUS = 10;
  private readonly TestMixer _test = new();

  [Theory]
  [InlineData(0, 1)]
  [InlineData(2.5f, 0.5625f)]
  [InlineData(5, 0.25f)]
  [InlineData(10, 0)]
  [InlineData(1e30f, 0)]
  public void FallsWithTheDistance(float distance, float volume) {
    Place(new Vector3(0, 0, -distance));
    AssertSides(volume * 0.8f, volume * 0.8f);
  }

  [Fact]
  public void HeightIsDistanceToo() {
    Place(new Vector3(0, 5, 0));
    AssertSides(0.2f, 0.2f);
  }

  [Theory]
  [InlineData(5, 0.1f, 0.2f)]
  [InlineData(-5, 0.2f, 0.1f)]
  public void TheFartherSideIsQuieter(float x, float left, float right) {
    Place(new Vector3(x, 0, 0));
    AssertSides(left, right);
  }

  [Fact]
  public void DistancesCountFromTheListener() {
    _test.Mixer.Listener = new AudioListener(new Vector3(100, 0, 0), Vector3.UnitX);
    Place(new Vector3(105, 0, 0));
    AssertSides(0.1f, 0.2f);
  }

  /// <summary>As when the camera goes to the other side of the scene.</summary>
  [Fact]
  public void SidesFollowTheListener() {
    // Only its direction matters.
    _test.Mixer.Listener = new AudioListener(Vector3.Zero, -3 * Vector3.UnitX);
    Place(new Vector3(5, 0, 0));
    AssertSides(0.2f, 0.1f);
  }

  [Fact]
  public void AMoveDoesNotClick() {
    var voice = Place(Vector3.Zero);
    _test.Read(10);
    voice.Position = new Vector3(0, 0, 5);
    Assert.Equal(new Vector3(0, 0, 5), voice.Position);
    AudioMixerTests.AssertSmooth(0.8f, _test.Read(TestMixer.RAMP), 0.2f);
  }

  [Fact]
  public void AMoveOfTheListenerDoesNotClick() {
    Place(Vector3.Zero);
    _test.Read(10);
    _test.Mixer.Listener = new AudioListener(new Vector3(0, 0, 5), Vector3.UnitX);
    AudioMixerTests.AssertSmooth(0.8f, _test.Read(TestMixer.RAMP), 0.2f);
  }

  [Fact]
  public void WithoutAPositionItPlaysTheSameEverywhere() {
    _test.Mixer.Listener = new AudioListener(new Vector3(100, 0, 0), Vector3.UnitX);
    var voice = Place(null);
    AssertSides(0.8f, 0.8f);
    voice.Position = Vector3.Zero;
    _test.Read(TestMixer.RAMP);
    AssertSides(0, 0);
    voice.Position = null;
    _test.Read(TestMixer.RAMP);
    AssertSides(0.8f, 0.8f);
  }

  [Fact]
  public void AStereoSoundComesFromASinglePlace() {
    var sound = new SoundData(2, [0.8f, 0]);
    _test.Mixer.Play(sound, _test.Group, new PlayOptions { Position = new Vector3(5, 0, 0), Radius = RADIUS });
    AssertSides(0.05f, 0.1f);
  }

  [Fact]
  public void ALoopGoesOnWhileNobodyHearsIt() {
    // Each second of the sound has a value of its own.
    var sound = new SoundData(1,
      [.. Enumerable.Range(0, SoundData.SAMPLE_RATE * 2).Select(index => index < SoundData.SAMPLE_RATE ? 0.2f : 0.6f)]);
    var far = new Vector3(0, 0, 50);
    var voice = _test.Mixer.Play(sound, _test.Group, new PlayOptions { Position = far, IsLooping = true });
    Assert.Equal(0, _test.Read(SoundData.SAMPLE_RATE * 3 + 10).Max(MathF.Abs));
    Assert.True(voice.IsPlaying);
    voice.Position = Vector3.Zero;
    Assert.Equal(0.6f, _test.ReadAfter(TestMixer.RAMP), 5);
  }

  [Fact]
  public void TheFarthestLosesItsPlace() {
    Voice[] voices = [
      .. Enumerable.Range(0, AudioMixer.MAXIMUM_VOICES)
        .Select(index => Place(new Vector3(0, 0, index == 20 ? 6 : 5), 0.001f))
    ];
    _test.Read(10);
    var tooFar = Place(new Vector3(0, 0, 7), 0.001f);
    _test.Read(TestMixer.RAMP + 1);
    Assert.False(tooFar.IsPlaying);
    Place(Vector3.Zero, 0.001f);
    _test.Read(TestMixer.RAMP + 1);
    Assert.Equal([20], voices.Index().Where(voice => !voice.Item.IsPlaying).Select(voice => voice.Index));
  }

  [Fact]
  public void MixingAllocatesNothing() {
    var voice = _test.Mixer.Play(TestMixer.Constant(0.1f, 100), _test.Group,
      new PlayOptions { Position = Vector3.One, IsLooping = true });
    _test.Read(TestMixer.RAMP * 10);
    voice.Position = Vector3.UnitZ;
    Assert.Equal(0, _test.MeasureAllocations());
  }

  [Theory]
  [InlineData(0)]
  [InlineData(-1)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void RefusesInvalidRadiuses(float radius)
    => Assert.Throws<ArgumentOutOfRangeException>(() => new PlayOptions { Radius = radius });

  [Theory]
  [InlineData(float.NaN)]
  [InlineData(float.NegativeInfinity)]
  public void RefusesPlacesThatDoNotExist(float value) {
    var voice = Place(Vector3.One);
    foreach (var place in new[] { new Vector3(value, 0, 0), new Vector3(0, value, 0), new Vector3(0, 0, value) }) {
      Assert.Throws<ArgumentOutOfRangeException>(() => new PlayOptions { Position = place });
      Assert.Throws<ArgumentOutOfRangeException>(() => voice.Position = place);
      Assert.Throws<ArgumentOutOfRangeException>(() => new AudioListener(place, Vector3.UnitX));
      Assert.Throws<ArgumentOutOfRangeException>(() => new AudioListener(Vector3.Zero, place));
    }

    Assert.Equal(Vector3.One, voice.Position);
  }

  [Fact]
  public void TheRightOfTheListenerNeedsADirection()
    => Assert.Throws<ArgumentOutOfRangeException>(() => new AudioListener(Vector3.Zero, Vector3.Zero));

  private Voice Place(Vector3? position, float value = 0.8f)
    => _test.Mixer.Play(TestMixer.Constant(value), _test.Group,
      new PlayOptions { Position = position, Radius = RADIUS });

  private void AssertSides(float left, float right) {
    var frame = _test.Read(1);
    Assert.Equal(left, frame[0], 5);
    Assert.Equal(right, frame[1], 5);
  }
}
