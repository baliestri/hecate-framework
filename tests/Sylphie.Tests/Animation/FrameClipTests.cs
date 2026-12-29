// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.Animation;

namespace Sylphie.Tests.Animation;

public sealed class FrameClipTests {
  private readonly static ImageFrame[] _frames = [Frame(0, 0.25f), Frame(1, 0.5f), Frame(2, 0.25f)];

  [Theory]
  [InlineData(0, 0)]
  [InlineData(0.24f, 0)]
  [InlineData(0.25f, 1)]
  [InlineData(0.74f, 1)]
  [InlineData(0.75f, 2)]
  [InlineData(0.99f, 2)]
  public void EachFrameHasItsOwnTime(float seconds, int frame) {
    Assert.Equal(_frames[frame].Source, new FrameClip(_frames).Sample(seconds));
    Assert.Equal(_frames[frame].Source, new FrameClip(_frames, PlaybackMode.Once).Sample(seconds));
  }

  [Theory]
  [InlineData(PlaybackMode.Loop, 1, 0)]
  [InlineData(PlaybackMode.Loop, 1.3f, 1)]
  [InlineData(PlaybackMode.Loop, 100.8f, 2)]
  [InlineData(PlaybackMode.Once, 1, 2)]
  [InlineData(PlaybackMode.Once, 1.3f, 2)]
  [InlineData(PlaybackMode.Once, float.MaxValue, 2)]
  public void TheModeSaysWhatComesAfterTheEnd(PlaybackMode mode, float seconds, int frame) {
    var clip = new FrameClip(_frames, mode);
    Assert.Equal((1, mode), (clip.Seconds, clip.Mode));
    Assert.Equal(_frames[frame].Source, clip.Sample(seconds));
  }

  [Fact]
  public void OneFrameIsAlwaysThere() {
    foreach (var mode in Enum.GetValues<PlaybackMode>())
      foreach (var seconds in new[] { 0, 0.1f, 5 })
        Assert.Equal(_frames[1].Source, new FrameClip([_frames[1]], mode).Sample(seconds));
  }

  [Fact]
  public void ChangingTheFramesAfterwardsChangesNothing() {
    ImageFrame[] frames = [.. _frames];
    var clip = new FrameClip(frames);
    Array.Fill(frames, Frame(9, 100));
    Assert.Equal(1, clip.Seconds);
    Assert.Equal(_frames[1].Source, clip.Sample(0.3f));
  }

  [Fact]
  public void NeedsAFrame()
    => Assert.Throws<ArgumentException>(() => new FrameClip([]));

  [Theory]
  [InlineData(0)]
  [InlineData(-1)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void AFrameLastsAFiniteTime(float seconds)
    => Assert.Throws<ArgumentOutOfRangeException>(() => new FrameClip([_frames[0], Frame(1, seconds)]));

  [Fact]
  public void AllTheFramesLastAFiniteTime()
    => Assert.Throws<ArgumentOutOfRangeException>(()
      => new FrameClip([Frame(0, float.MaxValue), Frame(1, float.MaxValue)]));

  [Fact]
  public void RefusesAnUnknownMode()
    => Assert.Throws<ArgumentOutOfRangeException>(() => new FrameClip(_frames, (PlaybackMode)2));

  [Theory]
  [InlineData(-0.1f)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void RefusesATimeThatDoesNotExist(float seconds) {
    foreach (var mode in Enum.GetValues<PlaybackMode>())
      Assert.Throws<ArgumentOutOfRangeException>(() => new FrameClip(_frames, mode).Sample(seconds));
  }

  [Fact]
  public void SamplingTakesNoMemory() {
    var clip = new FrameClip(_frames);
    var sum = clip.Sample(0).X;
    var before = GC.GetAllocatedBytesForCurrentThread();
    for (var step = 0; step < 1000; step++) sum += clip.Sample(step * 0.01f).X;

    Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    Assert.True(sum > 0);
  }

  private static ImageFrame Frame(int number, float seconds)
    => new(new RectangleF(number, 0, 1, 1), seconds);
}
