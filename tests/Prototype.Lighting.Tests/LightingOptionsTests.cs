// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Prototype.Lighting.Tests;

public sealed class LightingOptionsTests {
  [Fact]
  public void UsesDefaults()
    => Assert.Equal(new LightingOptions(1600, 900, LightPreset.Day, 0, null, 0), LightingOptions.Parse([]));

  [Fact]
  public void ReadsEveryOption()
    => Assert.Equal(
      new LightingOptions(1920, 1080, LightPreset.Night, 3, "night.png", 700),
      LightingOptions.Parse([
        "--size", "1920x1080", "--preset", "night", "--turns", "3", "--capture", "night.png", "--time", "700"
      ]));

  [Fact]
  public void ReadsWhereTheCameraLooks() {
    var options = LightingOptions.Parse(["--target", "12.5,-8", "--zoom", "-3"]);
    Assert.Equal(new Vector2(12.5f, -8), options.Target);
    Assert.Equal(-3, options.Zoom);
  }

  [Fact]
  public void ReadsTheNumberOfLamps() {
    Assert.Equal(LightingScene.DEFAULT_LAMPS, LightingOptions.Parse([]).Lamps);
    Assert.Equal(256, LightingOptions.Parse(["--lamps", "256"]).Lamps);
  }

  [Fact]
  public void ReadsTheOpacity() {
    Assert.Null(LightingOptions.Parse([]).Opacity);
    Assert.Equal(0, LightingOptions.Parse(["--opacity", "0"]).Opacity);
    Assert.Equal(0.25f, LightingOptions.Parse(["--opacity", "0.25"]).Opacity);
  }

  [Fact]
  public void ReadsTheAir() {
    Assert.Equal(Air.Disabled, LightingOptions.Parse([]).Air);
    Assert.Equal(Air.Disabled, LightingOptions.Parse(["--air", "off"]).Air);
    Assert.Equal(new Air(Vector3.One, 0.05f, -1, 2.5f), LightingOptions.Parse(["--air", "0.05,-1,2.5"]).Air);
  }

  [Fact]
  public void ReadsTheSecondsOfTheBenchmark() {
    Assert.Null(LightingOptions.Parse([]).BenchmarkSeconds);
    Assert.Equal(15, LightingOptions.Parse(["--benchmark", "15"]).BenchmarkSeconds);
  }

  [Theory]
  [InlineData("day", LightPreset.Day)]
  [InlineData("dusk", LightPreset.Dusk)]
  [InlineData("night", LightPreset.Night)]
  [InlineData("wide", LightPreset.Wide)]
  [InlineData("lamps", LightPreset.Lamps)]
  [InlineData("fade", LightPreset.Fade)]
  public void ReadsEachPreset(string value, LightPreset expected)
    => Assert.Equal(expected, LightingOptions.Parse(["--preset", value]).Preset);

  [Theory]
  [InlineData("--size", "1920")]
  [InlineData("--size", "0x1080")]
  [InlineData("--preset", "noon")]
  [InlineData("--preset", "Day")]
  [InlineData("--turns", "x")]
  [InlineData("--target", "12")]
  [InlineData("--target", "1,x")]
  [InlineData("--target", "NaN,0")]
  [InlineData("--zoom", "far")]
  [InlineData("--time", "-1")]
  [InlineData("--benchmark", "0")]
  [InlineData("--opacity", "1.1")]
  [InlineData("--opacity", "-0.1")]
  [InlineData("--opacity", "half")]
  [InlineData("--air", "0.1,0")]
  [InlineData("--air", "-0.1,0,4")]
  [InlineData("--air", "0.1,4,4")]
  [InlineData("--air", "x,0,4")]
  [InlineData("--lamps", "0")]
  [InlineData("--lamps", "257")]
  [InlineData("--capture")]
  [InlineData("--unknown")]
  public void RejectsInvalidArguments(params string[] arguments) {
    var error = Assert.Throws<FormatException>(() => LightingOptions.Parse(arguments));
    Assert.Contains(arguments[0], error.Message, StringComparison.Ordinal);
  }
}
