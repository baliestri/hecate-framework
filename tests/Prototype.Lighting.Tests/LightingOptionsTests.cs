// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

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

  [Theory]
  [InlineData("day", LightPreset.Day)]
  [InlineData("dusk", LightPreset.Dusk)]
  [InlineData("night", LightPreset.Night)]
  public void ReadsEachPreset(string value, LightPreset expected)
    => Assert.Equal(expected, LightingOptions.Parse(["--preset", value]).Preset);

  [Theory]
  [InlineData("--size", "1920")]
  [InlineData("--size", "0x1080")]
  [InlineData("--preset", "noon")]
  [InlineData("--preset", "Day")]
  [InlineData("--turns", "x")]
  [InlineData("--time", "-1")]
  [InlineData("--capture")]
  [InlineData("--unknown")]
  public void RejectsInvalidArguments(params string[] arguments) {
    var error = Assert.Throws<FormatException>(() => LightingOptions.Parse(arguments));
    Assert.Contains(arguments[0], error.Message, StringComparison.Ordinal);
  }
}
