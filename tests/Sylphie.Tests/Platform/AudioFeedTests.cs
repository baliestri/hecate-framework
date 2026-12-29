// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;
using Sylphie.Platform;

namespace Sylphie.Tests.Platform;

public sealed class AudioFeedTests {
  /// <summary>Platform does not know Assets, so nothing else keeps the two equal.</summary>
  [Fact]
  public void TheOutputUsesTheRateOfTheSounds()
    => Assert.Equal(SoundData.SAMPLE_RATE, AudioOutput.SAMPLE_RATE);

  [Fact]
  public void AsksForEachBlock() {
    var next = 0;
    var feed = new AudioFeed(block => block.Fill(++next));
    var samples = new float[4];
    Assert.True(feed.Fill(samples));
    Assert.Equal([1, 1, 1, 1], samples);
    Assert.True(feed.Fill(samples));
    Assert.Equal([2, 2, 2, 2], samples);
    Assert.Null(feed.Failure);
  }

  [Fact]
  public void KeepsTheFirstErrorAndNeverAsksAgain() {
    var calls = 0;
    var error = new InvalidOperationException("Broken.");
    var feed = new AudioFeed(_ =>
    {
      calls++;
      throw error;
    });
    Assert.False(feed.Fill(new float[4]));
    Assert.False(feed.Fill(new float[4]));
    Assert.Equal(1, calls);
    Assert.Same(error, feed.Failure);
  }
}
