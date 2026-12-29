// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;
using Sylphie.Audio;
using Sylphie.Tests.Assets;

namespace Sylphie.Tests.Audio;

public sealed class MusicTests {
  private const int BLOCK = TestMixer.RAMP;
  private const int SECOND = SoundData.SAMPLE_RATE;

  /// <summary>Hertz of <see cref="TestMusic.Low" />.</summary>
  private const int LOW = 400;

  /// <summary>Hertz of <see cref="TestMusic.High" />.</summary>
  private const int HIGH = 1200;

  /// <summary>How strong each music is in its file.</summary>
  private const float FULL = 0.5f;

  private readonly TestMixer _test = new();

  private Music Music => _test.Mixer.Music;

  [Fact]
  public void PlaysAsInItsFile() {
    Music.Play(TestMusic.Low);
    Assert.Equal(Decode(TestMusic.Low, SECOND), _test.Read(SECOND));
  }

  [Fact]
  public void StartsAgainWithoutAGap() {
    Music.Play(TestMusic.Low);
    var start = _test.Read(1000);
    _test.Read(SECOND - 1300);
    var turn = _test.Read(1300);
    Assert.Equal(Decode(TestMusic.Low, SECOND)[^600..], turn[..600]);
    Assert.Equal(start, turn[600..]);
  }

  [Fact]
  public void FollowsItsVolumeAndTheOneOfTheMixer() {
    Music.Volume = 0.5f;
    _test.Mixer.Volume = 0.5f;
    _test.Group.Volume = 0;
    Music.Play(TestMusic.Low);
    Assert.Equal(FULL / 4, MeasureNext(LOW), 0.01f);
  }

  [Fact]
  public void AVolumeChangesLittleByLittle() {
    Music.Play(TestMusic.Low);
    _test.Read(BLOCK);
    Music.Volume = 0;
    var change = _test.Read(BLOCK);
    Assert.Equal(FULL / 2, TestMusic.Measure(change, LOW), 0.03f);
    Assert.Equal(0, MeasureNext(LOW), 0.001f);
  }

  [Fact]
  public void AppearsLittleByLittle() {
    Music.Play(TestMusic.Low, 1);
    Assert.Equal(0, MeasureNext(LOW), 0.01f);
    _test.Read(SECOND / 2 - BLOCK);
    var half = MeasureNext(LOW);
    Assert.InRange(half, 0.6f * FULL, 0.8f * FULL);
    _test.Read(SECOND / 2 - BLOCK);
    Assert.Equal(FULL, MeasureNext(LOW), 0.01f);
  }

  [Fact]
  public void AnotherOneTakesItsPlace() {
    Music.Play(TestMusic.Low);
    _test.Read(BLOCK);
    Music.Play(TestMusic.High, 1);
    _test.Read(SECOND / 2);
    var half = _test.Read(BLOCK);
    Assert.InRange(TestMusic.Measure(half, LOW), 0.6f * FULL, 0.8f * FULL);
    Assert.InRange(TestMusic.Measure(half, HIGH), 0.6f * FULL, 0.8f * FULL);
    _test.Read(SECOND / 2);
    var end = _test.Read(BLOCK);
    Assert.Equal(0, TestMusic.Measure(end, LOW), 0.001f);
    Assert.Equal(FULL, TestMusic.Measure(end, HIGH), 0.01f);
  }

  /// <summary>The powers of two musics add up, so half of each one would sound weaker than any of them.</summary>
  [Fact]
  public void AChangeOfMusicKeepsTheStrength() {
    Music.Play(TestMusic.Low);
    _test.Read(BLOCK);
    Music.Play(TestMusic.High, 1);
    for (var index = 0; index < 100; index++) {
      var block = _test.Read(BLOCK);
      var strength = float.Hypot(TestMusic.Measure(block, LOW), TestMusic.Measure(block, HIGH));
      Assert.InRange(strength, 0.95f * FULL, 1.02f * FULL);
    }
  }

  [Fact]
  public void AskingForTheSameChangesNothing() {
    var other = new TestMixer();
    foreach (var test in new[] { _test, other }) {
      test.Mixer.Music.Play(TestMusic.Low, 0.1f);
      test.Read(BLOCK);
    }

    // It is still appearing, and goes on at the same pace.
    Music.Play(TestMusic.Low, 5);
    Assert.Equal(other.Read(SECOND), _test.Read(SECOND));
  }

  [Fact]
  public void AThirdOneStartsFromWhatIsHeard() {
    var third = MusicLoader.Load(TestMusic.GetPath("mono"));
    Music.Play(TestMusic.High);
    _test.Read(BLOCK);
    Music.Play(third, 1);
    _test.Read(SECOND / 4);
    var before = _test.Read(BLOCK);
    // It has the pitch of the third one, but its right side is weaker.
    Music.Play(TestMusic.Low, 1);
    var after = _test.Read(BLOCK);
    Assert.Equal(TestMusic.Measure(before, HIGH), TestMusic.Measure(after, HIGH), 0.02f);
    Assert.Equal(TestMusic.Measure(before, LOW), TestMusic.Measure(after, LOW), 0.02f);
    _test.Read(SECOND);
    var end = _test.Read(BLOCK);
    Assert.Equal(0, TestMusic.Measure(end, HIGH), 0.001f);
    Assert.Equal(FULL, TestMusic.Measure(end, LOW), 0.01f);
    Assert.Equal(FULL / 2, TestMusic.Measure(end, LOW, 1), 0.01f);
  }

  [Fact]
  public void OneThatWasLeavingComesBackWhereItWas() {
    Music.Play(TestMusic.Low);
    _test.Read(BLOCK);
    Music.Play(TestMusic.High, 1);
    _test.Read(SECOND / 2);
    var before = MeasureNext(LOW);
    Music.Play(TestMusic.Low, 0.1f);
    Assert.Equal(before, MeasureNext(LOW), 0.05f);
    // At the end of the change, only it is left, at the frame where it would be.
    _test.Read(SECOND / 10);
    var frames = BLOCK * 3 + SECOND / 2 + SECOND / 10;
    Assert.Equal(Decode(TestMusic.Low, frames + BLOCK)[(frames * 2)..], _test.Read(BLOCK));
  }

  [Fact]
  public void ASlowerChangeDoesNotKeepOneThatWasLeaving() {
    Music.Play(TestMusic.Low);
    _test.Read(BLOCK);
    Music.Play(TestMusic.High, 0.1f);
    _test.Read(SECOND / 20);
    Music.Play(MusicLoader.Load(TestMusic.GetPath("mono")), 60);
    _test.Read(SECOND / 20);
    Assert.Equal(0, MeasureNext(LOW), 0.01f);
  }

  [Theory]
  [InlineData(0, BLOCK)]
  [InlineData(0.5f, SECOND / 2)]
  public void StopFades(float fade, int frames) {
    Music.Play(TestMusic.Low);
    _test.Read(BLOCK);
    Music.Stop(fade);
    var end = _test.Read(frames);
    Assert.InRange(TestMusic.Measure(end[..frames], LOW), 0.7f * FULL, FULL);
    Assert.All(end[^4..], sample => Assert.Equal(0, sample, 0.01f));
    Assert.All(_test.Read(BLOCK), sample => Assert.Equal(0, sample));
  }

  [Theory]
  [InlineData(0.1f, 5)]
  [InlineData(5, 0.1f)]
  public void TheShortestStopCounts(float first, float second) {
    Music.Play(TestMusic.Low);
    _test.Read(BLOCK);
    Music.Stop(first);
    Music.Stop(second);
    _test.Read(SECOND / 10);
    Assert.All(_test.Read(BLOCK), sample => Assert.Equal(0, sample));
  }

  [Fact]
  public void StartsFromTheBeginningAfterTheEnd() {
    Music.Play(TestMusic.Low);
    _test.Read(5000);
    Music.Stop();
    _test.Read(BLOCK);
    Music.Play(TestMusic.Low);
    Assert.Equal(Decode(TestMusic.Low, BLOCK), _test.Read(BLOCK));
  }

  [Fact]
  public void OnlyTheLastRequestBeforeABlockIsHeard() {
    Music.Play(TestMusic.Low);
    Music.Play(TestMusic.High);
    Assert.Equal(Decode(TestMusic.High, BLOCK), _test.Read(BLOCK));

    Music.Play(TestMusic.Low);
    Music.Stop();
    _test.Read(BLOCK);
    Assert.All(_test.Read(BLOCK), sample => Assert.Equal(0, sample));
  }

  [Fact]
  public void KnowsWhichOnePlays() {
    Assert.Null(Music.Current);
    Music.Play(TestMusic.Low);
    Assert.Same(TestMusic.Low, Music.Current);
    Music.Play(TestMusic.High, 1);
    Assert.Same(TestMusic.High, Music.Current);
    Music.Stop(1);
    Assert.Null(Music.Current);
  }

  [Fact]
  public void DoesNotTakeThePlaceOfASound() {
    var voices = new List<Voice>();
    for (var index = 0; index < AudioMixer.MAXIMUM_VOICES; index++) voices.Add(_test.Play(TestMixer.Constant(0.001f)));

    Music.Play(TestMusic.Low);
    Assert.Equal(FULL, MeasureNext(LOW), 0.01f);
    Assert.All(voices, voice => Assert.True(voice.IsPlaying));
  }

  [Fact]
  public void TheBlocksDoNotChangeTheMusic() {
    var other = new TestMixer();
    foreach (var test in new[] { _test, other }) {
      test.Mixer.Music.Play(TestMusic.Low);
      test.Read(BLOCK);
      test.Mixer.Music.Play(TestMusic.High, 0.05f);
      test.Mixer.Music.Volume = 0.3f;
    }

    var whole = _test.Read(5000);
    var parts = new List<float>();
    foreach (var frames in new[] { 1, 99, 700, 1500, 2700 }) parts.AddRange(other.Read(frames));

    Assert.All(whole.Zip(parts), pair => Assert.Equal(pair.First, pair.Second, 0.0001f));
  }

  [Fact]
  public void AWrongRequestChangesNothing() {
    Assert.Throws<ArgumentNullException>(() => Music.Play(null!));
    foreach (var fade in new[] { -1, float.NaN, float.PositiveInfinity }) {
      Assert.Throws<ArgumentOutOfRangeException>(() => Music.Play(TestMusic.Low, fade));
      Assert.Throws<ArgumentOutOfRangeException>(() => Music.Stop(fade));
    }

    Assert.Throws<ArgumentOutOfRangeException>(() => Music.Volume = 1.1f);
    Assert.Null(Music.Current);
    Assert.All(_test.Read(BLOCK), sample => Assert.Equal(0, sample));
  }

  [Fact]
  public void MixingAllocatesNothing() {
    Music.Play(TestMusic.Low);
    _test.Read(BLOCK);
    Music.Play(TestMusic.High, 0.5f);
    // The measure goes through the rest of the change, its end, and the turn of the music.
    _test.Read(BLOCK);
    Assert.Equal(0, _test.MeasureAllocations());
  }

  private static float[] Decode(MusicData music, int frames) {
    using var reader = music.Open();
    var samples = new float[frames * 2];
    reader.Read(samples);
    return samples;
  }

  private float MeasureNext(int hertz)
    => TestMusic.Measure(_test.Read(BLOCK), hertz);
}
