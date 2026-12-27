// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;
using Sylphie.Audio;

namespace Sylphie.Tests.Audio;

public sealed class VoiceLimitTests {
  private const int LIMIT = AudioMixer.MAXIMUM_VOICES;
  private readonly TestMixer _test = new();

  [Fact]
  public void EveryPlaceCanBeUsed() {
    var voices = Fill(0.5f);
    Assert.All(voices, voice => Assert.True(voice.IsPlaying));
  }

  [Fact]
  public void ALouderSoundTakesThePlaceOfTheWeakest() {
    var voices = Fill(0.5f);
    voices[20].Volume = 0.1f;
    _test.Read(TestMixer.RAMP);
    var last = _test.Play(TestMixer.Constant(0.001f), 0.2f);
    _test.Read(TestMixer.RAMP + 1);
    Assert.True(last.IsPlaying);
    Assert.Equal([20], voices.Index().Where(voice => !voice.Item.IsPlaying).Select(voice => voice.Index));
  }

  [Fact]
  public void TheWeakestSoundDoesNotPlayWhenItIsTheNewOne() {
    var voices = Fill(0.5f);
    var last = _test.Play(TestMixer.Constant(0.001f), 0.4f);
    _test.Read(TestMixer.RAMP + 1);
    Assert.False(last.IsPlaying);
    Assert.All(voices, voice => Assert.True(voice.IsPlaying));
  }

  [Fact]
  public void TheOldestLeavesWhenAllAreEqual() {
    var voices = Fill(0.5f);
    var last = _test.Play(TestMixer.Constant(0.001f), 0.5f);
    _test.Read(TestMixer.RAMP + 1);
    Assert.True(last.IsPlaying);
    Assert.False(voices[0].IsPlaying);
    Assert.All(voices[1..], voice => Assert.True(voice.IsPlaying));
  }

  [Fact]
  public void GroupsCountForWhoIsTheWeakest() {
    var quiet = _test.Mixer.AddGroup();
    quiet.Volume = 0.1f;
    var weakest = _test.Mixer.Play(TestMixer.Constant(0.001f), quiet);
    Fill(0.5f, LIMIT - 1);
    _test.Play(TestMixer.Constant(0.001f), 0.5f);
    _test.Read(TestMixer.RAMP + 1);
    Assert.False(weakest.IsPlaying);
  }

  [Fact]
  public void WhoLeavesDoesNotClick() {
    var weakest = _test.Play(TestMixer.Constant(0.8f), 0.5f);
    for (var index = 1; index < LIMIT; index++) _test.Play(TestMixer.Constant(0));

    _test.Read(10);
    _test.Play(TestMixer.Constant(0));
    AudioMixerTests.AssertSmooth(0.4f, _test.Read(TestMixer.RAMP + 1), 0);
    Assert.False(weakest.IsPlaying);
  }

  [Fact]
  public void ASoundThatIsStoppingGetsWeaker() {
    var voices = Fill(0.5f);
    voices[5].Stop(1);
    _test.Read(SoundData.SAMPLE_RATE * 9 / 10);
    var last = _test.Play(TestMixer.Constant(0.001f), 0.1f);
    _test.Read(TestMixer.RAMP + 1);
    Assert.True(last.IsPlaying);
    Assert.Equal([5], voices.Index().Where(voice => !voice.Item.IsPlaying).Select(voice => voice.Index));
  }

  [Fact]
  public void TheLimitHoldsWhileOthersAreLeaving() {
    var voices = Fill(0.5f).ToList();
    for (var index = 0; index < 5; index++) {
      voices.Add(_test.Play(TestMixer.Constant(0.001f)));
      _test.Read(1);
    }

    _test.Read(TestMixer.RAMP + 1);
    Assert.Equal(LIMIT, voices.Count(voice => voice.IsPlaying));
  }

  [Fact]
  public void ABurstKeepsTheLimit() {
    Voice[] voices = [.. Enumerable.Range(0, 1000).Select(_ => _test.Play(TestMixer.Constant(0.0001f)))];
    // The ones that lost their places before the first block are never heard.
    Assert.Equal(LIMIT * 0.0001f, _test.ReadAfter(0), 5);
    _test.Read(TestMixer.RAMP + 1);
    Assert.Equal(LIMIT, voices.Count(voice => voice.IsPlaying));
  }

  [Fact]
  public void SoundsDoNotPileUpWhileNobodyReads() {
    var sound = new SoundData(1, [0.5f]);
    Voice[] voices = [.. Enumerable.Range(0, 100_000).Select(_ => _test.Play(sound))];
    Assert.InRange(voices.Count(voice => voice.IsPlaying), LIMIT, 1000);
  }

  [Fact]
  public void MixingAllocatesNothing() {
    // The first reads compile the code and make room for the sounds.
    Fill(0.5f);
    _test.Play(TestMixer.Constant(0.1f));
    var block = new float[960];
    for (var index = 0; index < 50; index++) _test.Mixer.Read(block);

    _test.Play(TestMixer.Constant(0.1f)).Stop(0.01f);
    var before = GC.GetAllocatedBytesForCurrentThread();
    for (var index = 0; index < 20; index++) _test.Mixer.Read(block);

    Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
  }

  private Voice[] Fill(float volume, int count = LIMIT) {
    Voice[] voices = [.. Enumerable.Range(0, count).Select(_ => _test.Play(TestMixer.Constant(0.001f), volume))];
    _test.Read(10);
    return voices;
  }
}
