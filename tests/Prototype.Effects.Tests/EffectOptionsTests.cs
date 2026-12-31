// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;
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
    Assert.Null(options.DepthOfField);
    Assert.Null(options.ColorGrading);
    Assert.Null(options.Air);
    Assert.Null(options.Table);
    Assert.Equal(SceneResolution.Window, options.Resolution);
  }

  [Fact]
  public void ReadsEveryOption() {
    var options = EffectOptions.Parse([
      "--size", "1920x1080", "--preset", "fog", "--occlusion", "0.5,2", "--bloom", "0.8,1", "--fog", "0.1,-5",
      "--focus", "38,2,0.5", "--grading", "-0.5,0.2,-1,FF0000,0.4", "--air", "0.05,-1,2.5",
      "--turns", "3", "--zoom", "-1.5", "--capture", "fog.png", "--benchmark", "15"
    ]);
    Assert.Equal((1920, 1080, ImageEffect.Fog), (options.Width, options.Height, options.Preset));
    Assert.Equal(new AmbientOcclusion(0.5f, 2), options.AmbientOcclusion);
    Assert.Equal(new Bloom(0.8f, 1), options.Bloom);
    Assert.Equal(new Fog(EffectMix.FogColor, 0.1f, -5), options.Fog);
    Assert.Equal(new DepthOfField(38, 2, 0.5f), options.DepthOfField);
    Assert.Equal(new ColorGrading(-0.5f, 0.2f, -1, new Vector4(1, 0, 0, 0.4f)), options.ColorGrading);
    Assert.Equal(new Air(Vector3.One, 0.05f, -1, 2.5f), options.Air);
    Assert.Equal((3, -1.5f, "fog.png", 15), (options.Turns, options.Zoom, options.Capture, options.BenchmarkSeconds));
  }

  [Fact]
  public void ReadsTheCamera() {
    Assert.True(EffectOptions.Parse(["--camera", "perspective"]).HasPerspective);
    Assert.False(EffectOptions.Parse(["--camera", "orbit"]).HasPerspective);
    Assert.False(EffectOptions.Parse([]).HasPerspective);
  }

  [Theory]
  [InlineData("disc", 0, 0)]
  [InlineData("3", 3, 0)]
  [InlineData("6,15", 6, 15)]
  [InlineData("8,-22.5", 8, -22.5f)]
  public void ReadsTheShapeOfTheBlur(string value, int sides, float degrees)
    => Assert.Equal(new BlurShape(sides, float.DegreesToRadians(degrees)),
      EffectOptions.Parse(["--shape", value]).Shape);

  [Fact]
  public void TheBlurIsADiscUnlessAskedFor()
    => Assert.Equal(BlurShape.Disc, EffectOptions.Parse([]).Shape);

  [Fact]
  public void TurnsEffectsOff() {
    var options = EffectOptions.Parse([
      "--occlusion", "off", "--bloom", "off", "--fog", "off", "--focus", "off", "--grading", "off", "--air", "off"
    ]);
    Assert.Equal(AmbientOcclusion.Disabled, options.AmbientOcclusion);
    Assert.Equal(Bloom.Disabled, options.Bloom);
    Assert.Equal(Fog.Disabled, options.Fog);
    Assert.Equal(DepthOfField.Disabled, options.DepthOfField);
    Assert.Equal(ColorGrading.Disabled, options.ColorGrading);
    Assert.Equal(Air.Disabled, options.Air);
  }

  [Theory]
  [InlineData("0.5", 0.5f, null, ImageFilter.Linear)]
  [InlineData("0.25,nearest", 0.25f, null, ImageFilter.Nearest)]
  [InlineData("1", 1f, null, ImageFilter.Linear)]
  [InlineData("360p", null, 360, ImageFilter.Linear)]
  [InlineData("360p,nearest", null, 360, ImageFilter.Nearest)]
  public void ReadsTheResolution(string value, float? scale, int? height, ImageFilter filter) {
    var resolution = EffectOptions.Parse(["--resolution", value]).Resolution;
    Assert.Equal((scale, height, filter), (resolution.Scale, resolution.Height, resolution.Filter));
  }

  [Fact]
  public void TheTintOfTheColorsIsOptional()
    => Assert.Equal(new ColorGrading(1, 0, 0.5f, Vector4.Zero),
      EffectOptions.Parse(["--grading", "1,0,0.5"]).ColorGrading);

  [Fact]
  public void ReadsTheColorTables() {
    Assert.Equal(new TableChoice("dusk"), Read("dusk"));
    Assert.Equal(new TableChoice("faded", "dusk", 0.25f), Read("faded,dusk,0.25"));
    Assert.Equal(new TableChoice(@"C:\my looks\Night.CUBE"), Read(@"C:\my looks\Night.CUBE"));
    Assert.Equal(new TableChoice("dusk", "night.cube", 1), Read("dusk,night.cube,1"));
    Assert.Null(Read("off"));

    static TableChoice? Read(string value) {
      return EffectOptions.Parse(["--table", value]).Table;
    }
  }

  [Theory]
  [InlineData("occlusion", ImageEffect.Occlusion)]
  [InlineData("bloom", ImageEffect.Bloom)]
  [InlineData("fog", ImageEffect.Fog)]
  [InlineData("focus", ImageEffect.DepthOfField)]
  [InlineData("grading", ImageEffect.ColorGrading)]
  [InlineData("air", ImageEffect.Air)]
  public void ReadsEachPreset(string value, ImageEffect expected)
    => Assert.Equal(expected, EffectOptions.Parse(["--preset", value]).Preset);

  [Theory]
  [InlineData("--table", "night")]
  [InlineData("--table", "")]
  [InlineData("--table", "look.png")]
  [InlineData("--table", "dusk,faded")]
  [InlineData("--table", "dusk,night,0.5")]
  [InlineData("--table", "dusk,faded,1.1")]
  [InlineData("--table", "dusk,faded,half")]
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
  [InlineData("--shape", "Disc")]
  [InlineData("--shape", "2")]
  [InlineData("--shape", "9")]
  [InlineData("--shape", "0")]
  [InlineData("--shape", "6,")]
  [InlineData("--shape", "6,NaN")]
  [InlineData("--shape", "6,15,1")]
  [InlineData("--shape", "off")]
  [InlineData("--focus", "40,2")]
  [InlineData("--focus", "-1,2,1")]
  [InlineData("--focus", "40,-2,1")]
  [InlineData("--focus", "40,2,-1")]
  [InlineData("--resolution", "0")]
  [InlineData("--resolution", "1.5")]
  [InlineData("--resolution", "0p")]
  [InlineData("--resolution", "p")]
  [InlineData("--resolution", "360")]
  [InlineData("--resolution", "0.5,linear")]
  [InlineData("--resolution", "0.5,nearest,1")]
  [InlineData("--grading", "1,0")]
  [InlineData("--grading", "11,0,0")]
  [InlineData("--grading", "0,1.1,0")]
  [InlineData("--grading", "0,0,-1.1")]
  [InlineData("--grading", "0,0,0,FF0000")]
  [InlineData("--grading", "0,0,0,FF00,0.5")]
  [InlineData("--grading", "0,0,0,GG0000,0.5")]
  [InlineData("--grading", "0,0,0,FF0000,1.1")]
  [InlineData("--air", "0.1,0")]
  [InlineData("--air", "-0.1,0,4")]
  [InlineData("--air", "0.1,4,4")]
  [InlineData("--air", "0.1,0,NaN")]
  [InlineData("--camera", "free")]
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
