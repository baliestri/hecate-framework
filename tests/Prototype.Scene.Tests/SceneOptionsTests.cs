// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Scene.Tests;

public sealed class SceneOptionsTests {
  [Fact]
  public void UsesDefaults()
    => Assert.Equal(new SceneOptions(1600, 900, 0, null), SceneOptions.Parse([]));

  [Fact]
  public void ReadsEveryOption()
    => Assert.Equal(
      new SceneOptions(1920, 1080, 3, "scene.png"),
      SceneOptions.Parse(["--size", "1920x1080", "--turns", "3", "--capture", "scene.png"]));

  [Theory]
  [InlineData("--size", "1920")]
  [InlineData("--size", "0x1080")]
  [InlineData("--turns", "x")]
  [InlineData("--capture")]
  [InlineData("--unknown")]
  public void RejectsInvalidArguments(params string[] arguments) {
    var error = Assert.Throws<FormatException>(() => SceneOptions.Parse(arguments));
    Assert.Contains(arguments[0], error.Message, StringComparison.Ordinal);
  }
}
