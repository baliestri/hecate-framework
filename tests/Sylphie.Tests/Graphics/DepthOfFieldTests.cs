// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class DepthOfFieldTests {
  private readonly static DepthOfField _focus = new(40, 3, 0.2f);

  /// <summary>The greatest radius is 2% of the image, so 0.2% for each meter gets there 10 meters after the range.</summary>
  [Theory]
  [InlineData(40, 0, 0)]
  [InlineData(43, 0, 0)]
  [InlineData(37, 0, 0)]
  [InlineData(48, 0, 0.5f)]
  [InlineData(32, 0.5f, 0)]
  [InlineData(53, 0, 1)]
  [InlineData(80, 0, 1)]
  [InlineData(0, 1, 0)]
  [InlineData(float.PositiveInfinity, 0, 1)]
  public void GrowsToEachSideOfTheRange(float depth, float near, float far)
    => AssertClose(new Vector2(near, far), _focus.GetBlur(depth));

  [Fact]
  public void WithoutARangeOnlyTheDistanceIsSharp() {
    var focus = _focus with { Range = 0 };
    Assert.Equal(Vector2.Zero, focus.GetBlur(40));
    AssertClose(new Vector2(0, 0.1f), focus.GetBlur(41));
    AssertClose(new Vector2(0.1f, 0), focus.GetBlur(39));
  }

  [Theory]
  [InlineData(0, false)]
  [InlineData(0.001f, true)]
  public void NeedsAStrength(float strength, bool expected)
    => Assert.Equal(expected, (_focus with { Strength = strength }).IsEnabled);

  [Fact]
  public void BlursNothingWhenItIsOff()
    => Assert.Equal(Vector2.Zero, DepthOfField.Disabled.GetBlur(float.PositiveInfinity));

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
    var uniforms = FocusUniforms.Create(new RenderFrame {
      View = camera.View, DepthOfField = _focus with { Distance = camera.Distance }
    });
    Assert.Equal(0, Measure(camera.Target), 3);
    Assert.Equal(0, Measure(camera.Target + camera.Right * 8), 3);
    Assert.Equal(0, Measure(camera.Target + Vector3.Cross(camera.Direction, camera.Right) * 8), 3);
    Assert.Equal(7, Measure(camera.Target - camera.Direction * 7), 3);
    Assert.Equal(-7, Measure(camera.Target + camera.Direction * 7), 3);

    float Measure(Vector3 point) {
      return Vector4.Dot(new Vector4(point, 1), uniforms.Plane);
    }
  }

  [Fact]
  public void GivesTheShaderHowMuchItGrows() {
    var settings = FocusUniforms.Create(new RenderFrame { DepthOfField = _focus }).Settings;
    Assert.Equal(3, settings.X);
    Assert.Equal(0.1f, settings.Y, 5);
  }

  [Fact]
  public void AFrameStartsWithoutItAndKeepsTheOneThatItReceives() {
    var frame = new RenderFrame();
    Assert.Equal(DepthOfField.Disabled, frame.DepthOfField);
    Assert.Equal(default, DepthOfField.Disabled);
    frame.DepthOfField = _focus;
    frame.Clear();
    Assert.Equal(_focus, frame.DepthOfField);
  }

  [Theory]
  [InlineData(-0.01f)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  [InlineData(float.NegativeInfinity)]
  public void RefusesValuesThatMakeNoSense(float value) {
    var frame = new RenderFrame { DepthOfField = _focus };
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.DepthOfField = _focus with { Distance = value });
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.DepthOfField = _focus with { Range = value });
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.DepthOfField = _focus with { Strength = value });
    Assert.Equal(_focus, frame.DepthOfField);
  }

  [Fact]
  public void ChangingItTakesNoMemory() {
    var frame = new RenderFrame();
    var before = GC.GetAllocatedBytesForCurrentThread();
    for (var index = 0; index < 100; index++) {
      frame.DepthOfField = _focus with { Distance = index };
      _ = FocusUniforms.Create(frame);
      _ = frame.DepthOfField.GetBlur(Fog.GetFarthestDepth(frame.Projection));
    }

    Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
  }

  /// <summary>The sizes of the textures, for images of any size.</summary>
  [Theory]
  [InlineData(1920, 1080, 960, 540, 92, 52)]
  [InlineData(1921, 1081, 960, 540, 92, 52)]
  [InlineData(3840, 2160, 1920, 1080, 90, 51)]
  [InlineData(1, 1, 1, 1, 1, 1)]
  [InlineData(2, 9, 1, 4, 1, 2)]
  public void HalvesTheImageAndDividesItInParts(uint width, uint height, uint halfWidth, uint halfHeight, uint columns,
    uint rows)
    => Assert.Equal(new FocusSizes(halfWidth, halfHeight, columns, rows), FocusSizes.Create(width, height));

  private static void AssertClose(Vector2 expected, Vector2 actual)
    => Assert.True(Vector2.Distance(expected, actual) < 0.0001f, $"{expected} and {actual}");
}
