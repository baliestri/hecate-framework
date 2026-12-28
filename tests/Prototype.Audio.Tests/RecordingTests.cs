// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Prototype.Audio.Tests;

public sealed class RecordingTests : IDisposable {
  private readonly string _path = Path.GetTempFileName();

  public void Dispose()
    => File.Delete(_path);

  [Fact]
  public void IsAlwaysTheSame()
    => Assert.Equal(Recording.Play(new SoundBoard()), Recording.Play(new SoundBoard()));

  [Fact]
  public void HasSomethingToHearAndEndsInSilence() {
    var samples = Recording.Play(new SoundBoard());
    Assert.Equal(Recording.SECONDS * SoundData.SAMPLE_RATE * 2, samples.Length);
    Assert.InRange(samples.Max(), 0.6f, 1);
    Assert.All(samples[^SoundData.SAMPLE_RATE..], sample => Assert.Equal(0, sample));
  }

  [Fact]
  public void HasMusicInItsLastPart() {
    var samples = Recording.Play(new SoundBoard());
    foreach (var second in new[] { 15, 17, 19, 21 })
      Assert.InRange(samples.AsSpan(second * SoundData.SAMPLE_RATE * 2, SoundData.SAMPLE_RATE).ToArray().Max(), 0.02f,
        0.8f);
  }

  [Fact]
  public void SavesAFileThatTheLoaderReads() {
    Recording.Save(_path, [0, 0.5f, -1, 1]);
    var sound = SoundLoader.Load(_path);
    Assert.Equal(2, sound.Channels);
    Assert.Equal([0, 0.5f, -1, 32767f / 32768], sound.Samples);
  }
}
