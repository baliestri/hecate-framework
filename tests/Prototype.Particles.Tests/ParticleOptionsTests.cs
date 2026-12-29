// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Particles.Tests;

public sealed class ParticleOptionsTests {
  [Fact]
  public void UsesDefaults() {
    var options = ParticleOptions.Parse([]);
    Assert.Equal((1600, 900, ParticlePreset.Fire), (options.Width, options.Height, options.Preset));
    Assert.Equal((0, 0, ParticleStage.DEFAULT_COUNT), (options.Turns, options.Zoom, options.Count));
    Assert.Equal((null, null, null, false),
      (options.Light, options.Capture, options.BenchmarkSeconds, options.IsPlain));
    Assert.Equal(3000, options.CaptureMilliseconds);
  }

  [Fact]
  public void ReadsEveryOption() {
    var options = ParticleOptions.Parse([
      "--size", "1920x1080", "--preset", "rain", "--light", "night", "--image", "off", "--turns", "3", "--zoom", "-2",
      "--count", "500", "--capture", "rain.png", "--time", "700", "--benchmark", "15"
    ]);
    Assert.Equal((1920, 1080, ParticlePreset.Rain), (options.Width, options.Height, options.Preset));
    Assert.Equal((3, -2, 500), (options.Turns, options.Zoom, options.Count));
    Assert.Equal((SceneLight.Night, "rain.png", 15, true),
      (options.Light, options.Capture, options.BenchmarkSeconds, options.IsPlain));
    Assert.Equal(700, options.CaptureMilliseconds);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(true, "--preset", "rain")]
  [InlineData(false, "--capture", "a.png")]
  [InlineData(false, "--benchmark", "5")]
  [InlineData(false, "--panel", "off")]
  [InlineData(true, "--panel", "on", "--capture", "a.png")]
  [InlineData(true, "--benchmark", "5", "--panel", "on")]
  public void ThePanelIsOnlyInAWindowThatStaysOpenUnlessItIsAskedFor(bool isShown, params string[] arguments)
    => Assert.Equal(isShown, ParticleOptions.Parse(arguments).ShowsPanel);

  [Fact]
  public void ReadsEachLight()
    => Assert.All(Enum.GetValues<SceneLight>(),
      light => Assert.Equal(light, ParticleOptions.Parse(["--light", light.ToString().ToLowerInvariant()]).Light));

  [Fact]
  public void ReadsEachPreset()
    => Assert.All(Enum.GetValues<ParticlePreset>(),
      preset => Assert.Equal(preset, ParticleOptions.Parse(["--preset", preset.ToString().ToLowerInvariant()]).Preset));

  [Theory]
  [InlineData("--size", "1920")]
  [InlineData("--size", "0x1080")]
  [InlineData("--preset", "snow")]
  [InlineData("--preset", "Fire")]
  [InlineData("--light", "dusk")]
  [InlineData("--image", "yes")]
  [InlineData("--panel", "1")]
  [InlineData("--turns", "-1")]
  [InlineData("--zoom", "far")]
  [InlineData("--count", "0")]
  [InlineData("--time", "-1")]
  [InlineData("--benchmark", "0")]
  [InlineData("--capture")]
  [InlineData("--unknown", "1")]
  public void RejectsInvalidArguments(params string[] arguments) {
    var error = Assert.Throws<FormatException>(() => ParticleOptions.Parse(arguments));
    Assert.Contains(arguments[0], error.Message, StringComparison.Ordinal);
  }
}
