// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Liquids.Tests;

public sealed class LiquidOptionsTests {
  [Fact]
  public void UsesDefaults() {
    var options = LiquidOptions.Parse([]);
    Assert.Equal((1600, 900, LiquidPreset.Pond), (options.Width, options.Height, options.Preset));
    Assert.Equal((LiquidEffects.None, 1, 1), (options.Effects, options.Opacity, options.Resolution));
    Assert.Equal((LiquidView.Orbit, LiquidLight.Day), (options.View, options.Light));
    Assert.Equal(WaterMix.Create(LiquidLook.Windy), options.CreateWater());
    Assert.Equal((0, 2, 0), (options.Turns, options.Zoom, options.CaptureMilliseconds));
    Assert.Equal((null, null), (options.Capture, options.BenchmarkSeconds));
    Assert.Equal((1, 0), (options.Speed, options.Shift));
    Assert.True(options.HasLiquids);
    Assert.True(options.HasOcclusion);
  }

  [Fact]
  public void ReadsEveryOption() {
    var options = LiquidOptions.Parse([
      "--size", "1920x1080", "--preset", "overlap", "--effects", "all", "--liquids", "off", "--occlusion", "off",
      "--opacity", "0.25", "--resolution", "0.5", "--camera", "low", "--light", "night", "--turns", "3",
      "--zoom", "-2.5", "--capture", "pond.png", "--time", "700", "--benchmark", "15",
      "--speed", "2.5", "--shift", "3840003.0078125"
    ]);
    Assert.Equal((2.5f, 3840003.0078125), (options.Speed, options.Shift));
    Assert.Equal((1920, 1080, LiquidPreset.Overlap), (options.Width, options.Height, options.Preset));
    Assert.Equal((LiquidEffects.All, 0.25f, 0.5f), (options.Effects, options.Opacity, options.Resolution));
    Assert.Equal((LiquidView.Low, LiquidLight.Night), (options.View, options.Light));
    Assert.Equal((3, -2.5f, 700), (options.Turns, options.Zoom, options.CaptureMilliseconds));
    Assert.Equal(("pond.png", 15), (options.Capture, options.BenchmarkSeconds));
    Assert.False(options.HasLiquids);
    Assert.False(options.HasOcclusion);
  }

  /// <summary>The values take the place of the ones of the look, whatever the order.</summary>
  [Fact]
  public void ReadsTheWater() {
    var options = LiquidOptions.Parse([
      "--clarity", "0.8", "--foam", "0.2", "--roughness", "0.3", "--crests", "0.4", "--ripples", "0.5", "--shine", "3",
      "--pixels", "12", "--look", "calm"
    ]);
    Assert.Equal(WaterMix.Create(LiquidLook.Calm) with {
      Clarity = 0.8f, Foam = 0.2f, FoamRoughness = 0.3f, Crests = 0.4f, Ripples = 0.5f, Shine = 3, PixelsPerMeter = 12
    }, options.CreateWater());
    Assert.Equal(LiquidLook.Calm, options.Look);
    Assert.Equal(WaterMix.Create(LiquidLook.Turbulent) with { Foam = 0 },
      LiquidOptions.Parse(["--look", "turbulent", "--foam", "0"]).CreateWater());
  }

  [Fact]
  public void ReadsEachName() {
    Assert.Equal(LiquidView.Perspective, LiquidOptions.Parse(["--camera", "perspective"]).View);
    Assert.All(Enum.GetValues<LiquidView>(),
      view => Assert.Equal(view, LiquidOptions.Parse(["--camera", view.ToString().ToLowerInvariant()]).View));
    Assert.All(Enum.GetValues<LiquidLook>(),
      look => Assert.Equal(WaterMix.Create(look),
        LiquidOptions.Parse(["--look", look.ToString().ToLowerInvariant()]).CreateWater()));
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
  [InlineData("--light", "dusk")]
  [InlineData("--look", "wavy")]
  [InlineData("--foam", "-1")]
  [InlineData("--roughness", "1.1")]
  [InlineData("--crests", "2")]
  [InlineData("--ripples", "NaN")]
  [InlineData("--shine", "-1")]
  [InlineData("--pixels", "many")]
  [InlineData("--speed", "-1")]
  [InlineData("--shift", "Infinity")]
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
