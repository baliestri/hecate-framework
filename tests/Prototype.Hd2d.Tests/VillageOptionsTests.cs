// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Prototype.Hd2d.Tests;

public sealed class VillageOptionsTests {
  [Fact]
  public void UsesDefaults() {
    var options = VillageOptions.Parse([]);
    Assert.Equal((1600, 900, 0, 0), (options.Width, options.Height, options.Turns, options.Zoom));
    Assert.Equal((Village.Start, 45), (options.Place, options.Facing));
    Assert.Equal((null, 3000), (options.Capture, options.CaptureMilliseconds));
    Assert.Equal((false, false), (options.IsNight, options.HasPerspective));
    Assert.Equal((false, 100, null), (options.IsRaining, options.Particles, options.Panel));
    Assert.Equal(Enum.GetValues<ImageEffect>(), options.Effects);
    Assert.Equal((100, 100, PixelSize.Window), (options.Bloom, options.Fog, options.Pixels));
    Assert.Equal((true, null), (options.HasTransparency, options.BenchmarkSeconds));
  }

  [Theory]
  [InlineData("all", 6)]
  [InlineData("none", 0)]
  [InlineData("occlusion,bloom,fog,air,focus,colors", 6)]
  [InlineData("air", 1)]
  public void ReadsTheEffects(string value, int count) {
    var effects = VillageOptions.Parse(["--effects", value]).Effects;
    Assert.Equal(count, effects.Distinct().Count());
    Assert.True(count != 1 || effects[0] is ImageEffect.Air);
  }

  [Fact]
  public void ReadsEveryOption() {
    var options = VillageOptions.Parse([
      "--size", "1920x1080", "--light", "night", "--camera", "perspective", "--turns", "3", "--zoom", "-2", "--place",
      "-1.5,8", "--facing", "405", "--walk", "-1,0.5", "--capture", "village.png", "--time", "700", "--rain", "on",
      "--particles", "150", "--panel", "effects", "--effects", "focus,fog", "--bloom", "50", "--fog", "200", "--pixels",
      "large", "--transparency", "off", "--benchmark", "5"
    ]);
    Assert.Equal((1920, 1080, 3, -2), (options.Width, options.Height, options.Turns, options.Zoom));
    Assert.Equal((new Vector2(-1.5f, 8), 45), (options.Place, options.Facing));
    Assert.Equal(new Vector2(-1, 0.5f), options.Walk);
    Assert.Equal(("village.png", 700), (options.Capture, options.CaptureMilliseconds));
    Assert.Equal((true, true), (options.IsNight, options.HasPerspective));
    Assert.Equal((true, 150, PanelPage.Effects), (options.IsRaining, options.Particles, options.Panel));
    Assert.Equal([ImageEffect.Focus, ImageEffect.Fog], options.Effects);
    Assert.Equal((50, 200, PixelSize.Large), (options.Bloom, options.Fog, options.Pixels));
    Assert.Equal((false, 5), (options.HasTransparency, options.BenchmarkSeconds));
  }

  [Theory]
  [InlineData("--size", "1920")]
  [InlineData("--size", "0x1080")]
  [InlineData("--light", "dusk")]
  [InlineData("--camera", "free")]
  [InlineData("--turns", "-1")]
  [InlineData("--zoom", "far")]
  [InlineData("--place", "1")]
  [InlineData("--place", "NaN,0")]
  [InlineData("--place", "-6.5,-6.5")]
  [InlineData("--place", "0,40")]
  [InlineData("--facing", "-90")]
  [InlineData("--walk", "up")]
  [InlineData("--time", "-1")]
  [InlineData("--rain", "yes")]
  [InlineData("--particles", "201")]
  [InlineData("--particles", "-1")]
  [InlineData("--panel", "on")]
  [InlineData("--effects", "blur")]
  [InlineData("--effects", "fog,")]
  [InlineData("--effects", "all,fog")]
  [InlineData("--bloom", "201")]
  [InlineData("--fog", "-1")]
  [InlineData("--pixels", "360")]
  [InlineData("--transparency", "half")]
  [InlineData("--benchmark", "0")]
  [InlineData("--snow", "on")]
  public void SaysWhatWasExpected(string name, string value)
    => Assert.StartsWith($"{name}: expected ",
      Assert.Throws<FormatException>(() => VillageOptions.Parse([name, value])).Message, StringComparison.Ordinal);

  [Fact]
  public void NeedsAValue()
    => Assert.Throws<FormatException>(() => VillageOptions.Parse(["--light"]));
}
