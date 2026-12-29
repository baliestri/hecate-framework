// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class FogTests {
  private readonly static Vector3 _color = new(0.5f, 0.6f, 0.7f);
  private readonly static Vector3 _background = new(0.1f, 0.2f, 0.3f);

  [Theory]
  [InlineData(0.1f, 40, 0, 1)]
  [InlineData(0.1f, 40, 40, 1)]
  [InlineData(0.1f, 40, 50, 0.367879f)]
  [InlineData(0.1f, 40, 60, 0.1353353f)]
  [InlineData(0.1f, -10, 0, 0.367879f)]
  [InlineData(0.1f, 40, float.PositiveInfinity, 0)]
  [InlineData(0, 40, 60, 1)]
  [InlineData(0, 40, float.PositiveInfinity, 1)]
  public void CoversMoreWhatIsFarther(float density, float start, float depth, float expected)
    => Assert.Equal(expected, new Fog(_color, density, start).GetTransmittance(depth), 5);

  [Theory]
  [InlineData(80)]
  [InlineData(1000)]
  public void FindsTheFarthestPlaneOfAProjection(float farthest) {
    AssertClose(Fog.GetFarthestDepth(Matrix4x4.CreateOrthographic(16, 9, 0.1f, farthest)));
    AssertClose(Fog.GetFarthestDepth(Matrix4x4.CreateOrthographic(16, 9, -20, farthest)));
    AssertClose(Fog.GetFarthestDepth(Matrix4x4.CreateOrthographicOffCenter(-3, 9, -2, 5, 0.1f, farthest)));
    AssertClose(Fog.GetFarthestDepth(Matrix4x4.CreatePerspectiveFieldOfView(1, 1.6f, 0.5f, farthest)));

    void AssertClose(float depth) {
      Assert.InRange(depth, farthest * 0.999f, farthest * 1.001f);
    }
  }

  [Fact]
  public void AProjectionCanHaveNoFarthestPlane()
    => Assert.Equal(float.PositiveInfinity, Fog.GetFarthestDepth(EndlessProjection()));

  [Fact]
  public void CoversTheBackgroundAsWhatIsFarthest() {
    var projection = Matrix4x4.CreateOrthographic(16, 9, 0.1f, 50);
    var covered = new Fog(_color, 0.1f, 40).CoverBackground(_background, projection);
    Assert.True(Vector3.Distance(Vector3.Lerp(_color, _background, MathF.Exp(-1)), covered) < 0.0001f);
  }

  [Fact]
  public void CoversTheWholeBackgroundWithoutAFarthestPlane()
    => Assert.Equal(_color, new Fog(_color, 0.001f, 40).CoverBackground(_background, EndlessProjection()));

  /// <summary>Exactly, or the images of a game without fog would change.</summary>
  [Fact]
  public void LeavesTheBackgroundAsItIsWhenItIsOff() {
    Assert.Equal(_background, Fog.Disabled.CoverBackground(_background, EndlessProjection()));
    Assert.Equal(_background, new Fog(_color, 0, 40).CoverBackground(_background, EndlessProjection()));
  }

  /// <summary>What the shader does with each point.</summary>
  [Theory]
  [InlineData(0)]
  [InlineData(1)]
  [InlineData(2)]
  [InlineData(3)]
  public void MeasuresInTheDirectionThatTheCameraLooks(int turns) {
    var camera = new OrbitCamera { Target = new Vector3(3, 1, -2) };
    camera.Turn(turns);
    camera.Update(10);
    var uniforms = FogUniforms.Create(new RenderFrame {
      View = camera.View, Fog = new Fog(_color, 0.25f, camera.Distance - 5)
    });
    Assert.Equal(new Vector4(_color, 0.25f), uniforms.Color);
    Assert.Equal(5, Measure(camera.Target), 3);
    // To the sides and to the top of the screen, nothing gets closer or farther.
    Assert.Equal(5, Measure(camera.Target + camera.Right * 8), 3);
    Assert.Equal(5, Measure(camera.Target + Vector3.Cross(camera.Direction, camera.Right) * 8), 3);
    Assert.Equal(12, Measure(camera.Target - camera.Direction * 7), 3);

    float Measure(Vector3 point) {
      return Vector4.Dot(new Vector4(point, 1), uniforms.Plane);
    }
  }

  [Fact]
  public void AFrameStartsWithoutFogAndKeepsTheOneThatItReceives() {
    var frame = new RenderFrame();
    Assert.Equal(Fog.Disabled, frame.Fog);
    Assert.Equal(default, Fog.Disabled);
    frame.Fog = new Fog(_color * 4, 0.1f, -3);
    frame.Clear();
    Assert.Equal(new Fog(_color * 4, 0.1f, -3), frame.Fog);
  }

  [Theory]
  [InlineData(-0.01f)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void RefusesValuesThatMakeNoSense(float value) {
    var fog = new Fog(_color, 0.1f, 40);
    var frame = new RenderFrame { Fog = fog };
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.Fog = fog with { Density = value });
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.Fog = fog with { Color = _color with { X = value } });
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.Fog = fog with { Color = _color with { Y = value } });
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.Fog = fog with { Color = _color with { Z = value } });
    Assert.Equal(fog, frame.Fog);
  }

  [Theory]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  [InlineData(float.NegativeInfinity)]
  public void RefusesAStartThatIsNowhere(float start)
    => Assert.Throws<ArgumentOutOfRangeException>(() => new RenderFrame().Fog = new Fog(_color, 0.1f, start));

  /// <summary>All that a frame calculates for the three effects.</summary>
  [Fact]
  public void AFrameWithEveryEffectTakesNoMemory() {
    var frame = new RenderFrame();
    Prepare();
    var before = GC.GetAllocatedBytesForCurrentThread();
    for (var index = 0; index < 100; index++) Prepare();

    Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

    void Prepare() {
      frame.AmbientOcclusion = AmbientOcclusion.Default;
      frame.Bloom = Bloom.Default;
      frame.Fog = new Fog(_color, 0.1f, 40);
      _ = FogUniforms.Create(frame);
      _ = PostUniforms.Create(frame, frame.Projection);
      _ = frame.Fog.CoverBackground(_background, frame.Projection);
    }
  }

  private static Matrix4x4 EndlessProjection()
    => Matrix4x4.CreatePerspectiveFieldOfView(1, 1.6f, 0.5f, float.PositiveInfinity);
}
