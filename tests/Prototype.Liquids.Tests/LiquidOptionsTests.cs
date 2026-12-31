// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Liquids.Tests;

public sealed class LiquidOptionsTests {
  [Fact]
  public void UsesDefaults() {
    var options = LiquidOptions.Parse([]);
    Assert.Equal((1600, 900, LiquidPreset.Pond), (options.Width, options.Height, options.Preset));
    Assert.Equal((LiquidEffects.None, 1, 1, null),
      (options.Effects, options.Opacity, options.Resolution, options.Clarity));
    Assert.Equal((0, 2, 0), (options.Turns, options.Zoom, options.CaptureMilliseconds));
    Assert.Equal((null, null), (options.Capture, options.BenchmarkSeconds));
    Assert.True(options.HasLiquids);
    Assert.True(options.HasOcclusion);
    Assert.False(options.HasPerspective);
  }

  [Fact]
  public void ReadsEveryOption() {
    var options = LiquidOptions.Parse([
      "--size", "1920x1080", "--preset", "overlap", "--effects", "all", "--liquids", "off", "--occlusion", "off",
      "--opacity", "0.25", "--clarity", "0.8", "--resolution", "0.5", "--camera", "perspective", "--turns", "3",
      "--zoom",
      "-2.5", "--capture", "pond.png", "--time", "700", "--benchmark", "15"
    ]);
    Assert.Equal((1920, 1080, LiquidPreset.Overlap), (options.Width, options.Height, options.Preset));
    Assert.Equal((LiquidEffects.All, 0.25f, 0.5f), (options.Effects, options.Opacity, options.Resolution));
    Assert.Equal(0.8f, options.Clarity);
    Assert.Equal((3, -2.5f, 700), (options.Turns, options.Zoom, options.CaptureMilliseconds));
    Assert.Equal(("pond.png", 15), (options.Capture, options.BenchmarkSeconds));
    Assert.False(options.HasLiquids);
    Assert.False(options.HasOcclusion);
    Assert.True(options.HasPerspective);
  }

  [Fact]
  public void ReadsEachName() {
    Assert.All(Enum.GetValues<LiquidPreset>(),
      preset => Assert.Equal(preset, LiquidOptions.Parse(["--preset", preset.ToString().ToLowerInvariant()]).Preset));
    Assert.All(Enum.GetValues<LiquidEffects>(),
      effects => Assert.Equal(effects,
        LiquidOptions.Parse(["--effects", effects.ToString().ToLowerInvariant()]).Effects));
  }

  [Theory]
  [InlineData("--size", "1920")]
  [InlineData("--size", "0x1080")]
  [InlineData("--preset", "lake")]
  [InlineData("--preset", "Pond")]
  [InlineData("--effects", "fog")]
  [InlineData("--liquids", "yes")]
  [InlineData("--occlusion", "")]
  [InlineData("--opacity", "1.1")]
  [InlineData("--opacity", "-0.1")]
  [InlineData("--clarity", "NaN")]
  [InlineData("--clarity", "-1")]
  [InlineData("--resolution", "0")]
  [InlineData("--resolution", "2")]
  [InlineData("--camera", "free")]
  [InlineData("--turns", "-1")]
  [InlineData("--zoom", "far")]
  [InlineData("--time", "-1")]
  [InlineData("--benchmark", "0")]
  [InlineData("--capture")]
  [InlineData("--unknown", "1")]
  public void RejectsInvalidArguments(params string[] arguments) {
    var error = Assert.Throws<FormatException>(() => LiquidOptions.Parse(arguments));
    Assert.Contains(arguments[0], error.Message, StringComparison.Ordinal);
  }
}
