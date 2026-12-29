// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;
using Sylphie.Audio;

namespace Sylphie.Tests.Audio;

public sealed class VoiceLoopTests {
  private readonly TestMixer _test = new();

  [Fact]
  public void StartsAgainWithoutAGap() {
    Loop(new SoundData(1, [0.1f, 0.2f, 0.3f]));
    Assert.Equal([0.1f, 0.2f, 0.3f, 0.1f, 0.2f, 0.3f, 0.1f], ReadLeft(7));
    Assert.Equal([0.2f, 0.3f], ReadLeft(2));
  }

  [Fact]
  public void StartsAgainInStereo() {
    Loop(new SoundData(2, [0.1f, 0.2f, 0.3f, 0.4f]));
    Assert.Equal([0.1f, 0.2f, 0.3f, 0.4f, 0.1f, 0.2f], _test.Read(3));
  }

  [Fact]
  public void StartsAgainWhenABlockEndsWithIt() {
    var voice = Loop(new SoundData(1, [0.1f, 0.2f, 0.3f]));
    _test.Read(3);
    Assert.True(voice.IsPlaying);
    Assert.Equal([0.1f, 0.2f], ReadLeft(2));
  }

  [Fact]
  public void AChangeRightAfterTheRestartDoesNotClick() {
    var voice = Loop(TestMixer.Constant(0.8f, 100));
    _test.Read(100);
    voice.Volume = 0;
    AudioMixerTests.AssertSmooth(0.8f, _test.Read(TestMixer.RAMP), 0);
  }

  [Fact]
  public void AFadeCrossesTheRestarts() {
    var voice = Loop(TestMixer.Constant(0.8f, 100));
    _test.Read(10);
    voice.Stop(0.5f);
    Assert.Equal(0.4f, _test.ReadAfter(SoundData.SAMPLE_RATE / 4), 3);
    Assert.True(voice.IsPlaying);
    _test.Read(SoundData.SAMPLE_RATE / 4);
    Assert.False(voice.IsPlaying);
    Assert.Equal(0, _test.ReadAfter(0));
  }

  private Voice Loop(SoundData sound)
    => _test.Mixer.Play(sound, _test.Group, new PlayOptions { IsLooping = true });

  private IEnumerable<float> ReadLeft(int frames)
    => _test.Read(frames).Where((_, index) => index % 2 == 0);
}
