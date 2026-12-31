// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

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

  [Fact]
  public void ReadsWhatACaptureSimulates() {
    var options = SceneOptions.Parse(["--time", "700", "--pointer", "0.25,1"]);
    Assert.Equal(700, options.CaptureMilliseconds);
    Assert.Equal(new Vector2(0.25f, 1), options.Pointer);
    Assert.Null(SceneOptions.Parse([]).Pointer);
  }

  [Fact]
  public void ReadsHowLongToMeasure() {
    Assert.Equal(15, SceneOptions.Parse(["--benchmark", "15"]).BenchmarkSeconds);
    Assert.Null(SceneOptions.Parse([]).BenchmarkSeconds);
  }

  [Fact]
  public void ReadsHowToLoad() {
    var options = SceneOptions.Parse(["--scene", "arch", "--delay", "500", "--reload", "200"]);
    Assert.Equal((Landmark.Arch, 500, 200), (options.Landmark, options.DelayMilliseconds, options.Reloads));
    options = SceneOptions.Parse([]);
    Assert.Equal((Landmark.Tower, 0, null), (options.Landmark, options.DelayMilliseconds, options.Reloads));
  }

  [Fact]
  public void ReadsTheCamera() {
    Assert.True(SceneOptions.Parse(["--camera", "perspective"]).HasPerspective);
    Assert.False(SceneOptions.Parse(["--camera", "orbit"]).HasPerspective);
    Assert.False(SceneOptions.Parse([]).HasPerspective);
  }

  [Theory]
  [InlineData("--camera", "free")]
  [InlineData("--scene", "castle")]
  [InlineData("--delay", "-1")]
  [InlineData("--reload", "0")]
  [InlineData("--size", "1920")]
  [InlineData("--size", "0x1080")]
  [InlineData("--turns", "x")]
  [InlineData("--capture")]
  [InlineData("--time", "-1")]
  [InlineData("--pointer", "0.5")]
  [InlineData("--pointer", "0.5,1.1")]
  [InlineData("--pointer", "0.5,NaN")]
  [InlineData("--benchmark", "0")]
  [InlineData("--unknown")]
  public void RejectsInvalidArguments(params string[] arguments) {
    var error = Assert.Throws<FormatException>(() => SceneOptions.Parse(arguments));
    Assert.Contains(arguments[0], error.Message, StringComparison.Ordinal);
  }
}
