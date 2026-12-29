// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Animation.Tests;

public sealed class AnimationOptionsTests {
  [Fact]
  public void UsesDefaults()
    => Assert.Equal(new AnimationOptions(1600, 900, 0, null, PuppetClip.Idle), AnimationOptions.Parse([]));

  [Fact]
  public void ReadsEveryOption()
    => Assert.Equal(
      new AnimationOptions(1920, 1080, 3, "jump.png", PuppetClip.Jump) { CaptureMilliseconds = 300 },
      AnimationOptions.Parse([
        "--size", "1920x1080", "--turns", "3", "--capture", "jump.png", "--clip", "jump", "--time", "300"
      ]));

  [Fact]
  public void ReadsTheClipToFadeFrom()
    => Assert.Equal(PuppetClip.Walk, AnimationOptions.Parse(["--from", "walk"]).From);

  [Theory]
  [InlineData("--size", "1920")]
  [InlineData("--size", "0x1080")]
  [InlineData("--turns", "x")]
  [InlineData("--time", "-1")]
  [InlineData("--clip", "swim")]
  [InlineData("--clip", "1")]
  [InlineData("--clip", "Idle")]
  [InlineData("--from", "swim")]
  [InlineData("--capture")]
  [InlineData("--unknown")]
  public void RejectsInvalidArguments(params string[] arguments) {
    var error = Assert.Throws<FormatException>(() => AnimationOptions.Parse(arguments));
    Assert.Contains(arguments[0], error.Message, StringComparison.Ordinal);
  }
}
