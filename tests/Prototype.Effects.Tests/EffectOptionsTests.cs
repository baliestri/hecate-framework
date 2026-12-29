// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Graphics;

namespace Prototype.Effects.Tests;

public sealed class EffectOptionsTests {
  [Fact]
  public void UsesDefaults() {
    var options = EffectOptions.Parse([]);
    Assert.Equal(new EffectOptions(1600, 900, ImageEffect.Occlusion), options);
    Assert.Null(options.AmbientOcclusion);
    Assert.Null(options.Bloom);
    Assert.Null(options.Fog);
  }

  [Fact]
  public void ReadsEveryOption() {
    var options = EffectOptions.Parse([
      "--size", "1920x1080", "--preset", "fog", "--occlusion", "0.5,2", "--bloom", "0.8,1", "--fog", "0.1,-5",
      "--turns", "3", "--zoom", "-1.5", "--capture", "fog.png", "--benchmark", "15"
    ]);
    Assert.Equal((1920, 1080, ImageEffect.Fog), (options.Width, options.Height, options.Preset));
    Assert.Equal(new AmbientOcclusion(0.5f, 2), options.AmbientOcclusion);
    Assert.Equal(new Bloom(0.8f, 1), options.Bloom);
    Assert.Equal(new Fog(EffectMix.FogColor, 0.1f, -5), options.Fog);
    Assert.Equal((3, -1.5f, "fog.png", 15), (options.Turns, options.Zoom, options.Capture, options.BenchmarkSeconds));
  }

  [Fact]
  public void TurnsEffectsOff() {
    var options = EffectOptions.Parse(["--occlusion", "off", "--bloom", "off", "--fog", "off"]);
    Assert.Equal(AmbientOcclusion.Disabled, options.AmbientOcclusion);
    Assert.Equal(Bloom.Disabled, options.Bloom);
    Assert.Equal(Fog.Disabled, options.Fog);
  }

  [Theory]
  [InlineData("occlusion", ImageEffect.Occlusion)]
  [InlineData("bloom", ImageEffect.Bloom)]
  [InlineData("fog", ImageEffect.Fog)]
  public void ReadsEachPreset(string value, ImageEffect expected)
    => Assert.Equal(expected, EffectOptions.Parse(["--preset", value]).Preset);

  [Theory]
  [InlineData("--size", "1920")]
  [InlineData("--size", "0x1080")]
  [InlineData("--preset", "blur")]
  [InlineData("--occlusion", "1")]
  [InlineData("--occlusion", "-1,1")]
  [InlineData("--occlusion", "1,-1")]
  [InlineData("--bloom", "1,x")]
  [InlineData("--bloom", "-1,1")]
  [InlineData("--bloom", "1,-1")]
  [InlineData("--fog", "-0.1,40")]
  [InlineData("--fog", "0.1,NaN")]
  [InlineData("--fog", "OFF")]
  [InlineData("--turns", "-1")]
  [InlineData("--zoom", "far")]
  [InlineData("--benchmark", "0")]
  [InlineData("--capture")]
  [InlineData("--unknown", "1")]
  public void RejectsInvalidArguments(params string[] arguments) {
    var error = Assert.Throws<FormatException>(() => EffectOptions.Parse(arguments));
    Assert.Contains(arguments[0], error.Message, StringComparison.Ordinal);
  }
}
