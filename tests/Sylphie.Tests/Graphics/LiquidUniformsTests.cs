// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class LiquidUniformsTests {
  private readonly static Vector3[] _points = [new(0, 0, 0), new(1.5f, 2, -3), new(-4, -1.25f, 2), new(3, 0.01f, 5)];

  /// <summary>The shader finds how deep a point is only from where the screen shows it and from its depth.</summary>
  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void FindTheHeightOfWhatTheScreenShows(bool hasPerspective) {
    var target = new Vector3(0.5f, 0, -1);
    var orbit = new OrbitCamera { Target = target };
    var perspective = new PerspectiveCamera { Target = target };
    var matrix = hasPerspective
      ? perspective.View * perspective.GetProjection(16 / 9f)
      : orbit.View * orbit.GetProjection(16 / 9f);
    var uniforms = LiquidUniforms.Create(new RenderFrame(), matrix);
    foreach (var point in _points) {
      var clip = Vector4.Transform(new Vector4(point, 1), matrix);
      var place = clip / clip.W;
      Assert.Equal(point.Y, Vector4.Dot(place, uniforms.Height) / Vector4.Dot(place, uniforms.Weight), 0.003f);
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
    Assert.Equal(20, uniforms.Pixels.X);
    // What all of them share stays, so it is calculated only once.
    Assert.Equal((before.ViewProjection, before.Height, before.Eye),
      (uniforms.ViewProjection, uniforms.Height, uniforms.Eye));
    Assert.Equal(GetAngles(before.Turns), GetAngles(uniforms.Turns));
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
