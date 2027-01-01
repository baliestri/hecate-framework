// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class LiquidUniformsTests {
  private readonly static Vector3[] _points = [new(0, 0, 0), new(1.5f, 2, -3), new(-4, -1.25f, 2), new(3, 0.01f, 5)];

  /// <summary>The shader finds where a point is only from where the screen shows it and from its depth.</summary>
  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void FindWhatTheScreenShows(bool hasPerspective) {
    var target = new Vector3(0.5f, 0, -1);
    var orbit = new OrbitCamera { Target = target };
    var perspective = new PerspectiveCamera { Target = target };
    var matrix = hasPerspective
      ? perspective.View * perspective.GetProjection(16 / 9f)
      : orbit.View * orbit.GetProjection(16 / 9f);
    var uniforms = LiquidUniforms.Create(new RenderFrame(), matrix);
    foreach (var point in _points) {
      var clip = Vector4.Transform(new Vector4(point, 1), matrix);
      var found = Vector4.Transform(clip / clip.W, uniforms.FromScreen);
      Assert.InRange(Vector3.Distance(point, found.AsVector3() / found.W), 0, 0.003f);
    }
  }

  /// <summary>What a square of the pattern shows is read where its middle is on the screen.</summary>
  [Fact]
  public void TakeAPointToTheScreen() {
    var matrix = Matrix4x4.CreateRotationX(0.3f) * Matrix4x4.CreateTranslation(1, 2, 3);
    Assert.Equal(matrix, LiquidUniforms.Create(new RenderFrame(), matrix).ViewProjection);
  }

  /// <summary>The light that a surface reflects goes to a place, or to one side when every ray of the camera does.</summary>
  [Fact]
  public void HaveWhereTheCameraIs() {
    var target = new Vector3(0.5f, 0, -1);
    var perspective = new PerspectiveCamera { Target = target };
    var orbit = new OrbitCamera { Target = target };
    var near = CreateFor(perspective).Eye;
    Assert.Equal(1, near.W);
    AssertClose(target + perspective.Direction * perspective.Distance, near.AsVector3());
    var far = CreateFor(orbit).Eye;
    Assert.Equal(0, far.W);
    AssertClose(orbit.Direction, far.AsVector3());
  }

  [Fact]
  public void HaveTheLookOfEachLiquid() {
    var uniforms = LiquidUniforms.Create(new RenderFrame { Time = 5 }, Matrix4x4.Identity);
    var before = uniforms;
    uniforms.Describe(new Liquid(Vector4.One) {
      Clarity = 0.1f, Foam = 0.2f, FoamRoughness = 0.3f, Crests = 0.4f, Ripples = 0.5f, Shine = 0.6f, Emission = 0.7f,
      ImageSize = 4, PixelsPerMeter = 20
    });
    Assert.Equal(new Vector4(0.1f, 0.2f, 0.3f, 0.4f), uniforms.Look);
    Assert.Equal(new Vector4(0.5f, 0.6f, 0.7f, 0.25f), uniforms.Surface);
    Assert.Equal(20, uniforms.Flow.X);
    // What all of them share stays, so it is calculated only once.
    Assert.Equal((before.ViewProjection, before.FromScreen, before.Eye),
      (uniforms.ViewProjection, uniforms.FromScreen, uniforms.Eye));
    Assert.Equal(GetAngles(before.Turns), GetAngles(uniforms.Turns));
  }

  [Fact]
  public void AStillLiquidStaysWhereItIs() {
    var flow = Describe(new Liquid(Vector4.One) { PixelsPerMeter = 20 });
    Assert.Equal((0, 0), (flow.Y, flow.Z));
  }

  [Theory]
  [InlineData(1.5)]
  [InlineData(-1.5)]
  public void HaveHowFarTheLiquidWent(double shift) {
    var flow = Describe(new Liquid(Vector4.One) { Shift = shift, ImageSize = 5 });
    Assert.Equal(((float)shift, (float)shift), (flow.Y, flow.Z));
  }

  /// <summary>A river that runs for days moves as well as at the start. A float would only have steps of centimeters.</summary>
  [Theory]
  [InlineData(0, 4)]
  [InlineData(0, 3)]
  [InlineData(20, 3)]
  public void AreTheSameAfterManyPeriods(float pixels, float imageSize) {
    var liquid = new Liquid(Vector4.One) { PixelsPerMeter = pixels, ImageSize = imageSize };
    foreach (var shift in (double[])[3, 3.0078125, 40.0625]) {
      // The pattern repeats every 64 meters, and the image every time that it ends.
      var (now, later) = (Describe(liquid with { Shift = shift }),
        Describe(liquid with { Shift = shift + 20_000 * 64 * 3 }));
      Assert.Equal(now.Y, later.Y, 0.00001f);
      Assert.Equal(now.Z, later.Z, 0.00001f);
    }
  }

  /// <summary>Where the numbers start again, the pattern and the image only go on.</summary>
  [Theory]
  [InlineData(0, 3)]
  [InlineData(0.7f, 3)]
  [InlineData(20, 5)]
  public void NeverJump(float pixels, float imageSize) {
    const double STEP = 0.01;
    var liquid = new Liquid(Vector4.One) { PixelsPerMeter = pixels, ImageSize = imageSize };
    var greatest = pixels > 0 ? 1 / pixels : (float)STEP;
    var last = Describe(liquid with { Shift = -200 });
    for (var step = 1; step <= 40_000; step++) {
      var flow = Describe(liquid with { Shift = step * STEP - 200 });
      AssertSmall(flow.Y - last.Y, 64);
      AssertSmall(flow.Z - last.Z, imageSize);
      last = flow;
    }

    void AssertSmall(float change, float period) {
      Assert.InRange(change - period * MathF.Floor(change / period + 0.25f), -0.0001f, greatest + 0.0001f);
    }
  }

  /// <summary>Less than a square would show the same square with something else in it.</summary>
  [Fact]
  public void GoInWholeSquares() {
    Assert.Equal(0.25f, Get(0.49));
    Assert.Equal(0.5f, Get(0.5));
    Assert.Equal(-0.25f, Get(-0.01));

    static float Get(double shift) {
      var flow = Describe(new Liquid(Vector4.One) { PixelsPerMeter = 4, Shift = shift });
      Assert.Equal(flow.Y, flow.Z);
      return flow.Y;
    }
  }

  [Fact]
  public void OnlyALiquidWithAThicknessHasALimit() {
    Assert.Equal(0.4f, Describe(new Liquid(Vector4.One) { Thickness = 0.4f }).W);
    Assert.True(Describe(new Liquid(Vector4.One)).W >= 1e30f);
  }

  private static Vector4 Describe(Liquid liquid) {
    var uniforms = new LiquidUniforms();
    uniforms.Describe(liquid);
    return uniforms.Flow;
  }

  private static LiquidUniforms CreateFor(ICamera camera) {
    var frame = new RenderFrame { View = camera.View, Projection = camera.GetProjection(16 / 9f) };
    return LiquidUniforms.Create(frame, frame.View * frame.Projection);
  }

  private static Vector2[] GetAngles(LiquidTurns turns)
    => [.. Enumerable.Range(0, LiquidTurns.COUNT).Select(index => LiquidTurnsTests.Get(turns, index))];

  private static void AssertClose(Vector3 expected, Vector3 actual)
    => Assert.InRange(Vector3.Distance(expected, actual), 0, 0.001f);
}
