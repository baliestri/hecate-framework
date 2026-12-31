// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Prototype.Watermill.Tests;

public sealed class OptionsTests {
  /// <summary>Without options, the program shows the shot and the light that were approved.</summary>
  [Fact]
  public void StartsWithTheChosenShot() {
    var options = Options.Parse([]);
    Assert.Equal(new Shot { FieldOfView = 22, Elevation = 19, Height = 14, Target = new Vector3(0.6f, 1.9f, 0) },
      options.Shot);
    Assert.True(options.Shot.HasPerspective);
    Assert.Equal((0.065f, 0.004f, 4.6f), (options.Ambient, options.Air, options.SunStrength));
    Assert.Equal(6, options.Effects.Count);
  }

  [Fact]
  public void ReadsEveryPartOfAShot() {
    var options = Options.Parse([
      "--size", "3840x2160", "--camera", "orthographic", "--target", "1,-2.5,3", "--yaw", "10", "--elevation", "30",
      "--fov", "12", "--height", "9", "--sun", "-40,35", "--focus", "4,0.5", "--water", "off", "--time", "7.5"
    ]);
    Assert.Equal((3840, 2160, 7.5f, false), (options.Width, options.Height, options.Time, options.HasWater));
    Assert.Equal(new Shot {
      HasPerspective = false, Target = new Vector3(1, -2.5f, 3), Yaw = 10, Elevation = 30, FieldOfView = 12, Height = 9
    }, options.Shot);
    Assert.Equal((new Vector2(-40, 35), new Vector2(4, 0.5f)), (options.Sun, options.Focus));
  }

  /// <summary>An effect that is off takes no time, and the others keep their values.</summary>
  [Fact]
  public void TurnsOnOnlyTheChosenEffects() {
    var frame = new RenderFrame();
    Options.Parse(["--effects", "air,focus"]).Apply(frame, 16 / 9f);
    Assert.NotEqual(Air.Disabled, frame.Air);
    Assert.NotEqual(DepthOfField.Disabled, frame.DepthOfField);
    Assert.Equal(Bloom.Disabled, frame.Bloom);
    Assert.Equal(AmbientOcclusion.Disabled, frame.AmbientOcclusion);
    Assert.Empty(Options.Parse(["--effects", "none"]).Effects);
  }

  [Theory]
  [InlineData("--size", "1920")]
  [InlineData("--size", "0x1080")]
  [InlineData("--camera", "wide")]
  [InlineData("--target", "1,2")]
  [InlineData("--fov", "wide")]
  [InlineData("--effects", "bloom,glow")]
  [InlineData("--water", "yes")]
  [InlineData("--density", "32")]
  public void RefusesWhatIsNotValid(string name, string value)
    => Assert.StartsWith(name, Assert.Throws<FormatException>(() => Options.Parse([name, value])).Message,
      StringComparison.Ordinal);

  [Fact]
  public void RefusesAnOptionWithoutAValue()
    => Assert.Throws<FormatException>(() => Options.Parse(["--air"]));
}
