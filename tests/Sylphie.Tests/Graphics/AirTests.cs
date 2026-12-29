// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class AirTests {
  private readonly static Air _air = new(new Vector3(1, 0.9f, 0.8f), 0.1f, -1, 4);

  public static TheoryData<int, int> Windows
    => new() {
      { 1920, 1080 }, { 1600, 900 }, { 1601, 901 }, { 3440, 1440 }, { 720, 1280 }, { 1024, 768 }, { 640, 640 },
      { 1, 1 },
      { 5000, 100 }, { 3, 900 }
    };

  [Fact]
  public void AFrameStartsWithoutAirAndKeepsTheOneThatItReceives() {
    var frame = new RenderFrame();
    Assert.Equal(Air.Disabled, frame.Air);
    Assert.Equal(default, Air.Disabled);
    frame.Air = _air;
    frame.Clear();
    Assert.Equal(_air, frame.Air);
  }

  [Theory]
  [InlineData(0, 0, 4, false)]
  [InlineData(0.1f, 2, 2, false)]
  [InlineData(0.0001f, 2, 2.001f, true)]
  [InlineData(0.1f, -5, -2, true)]
  public void NeedsADensityAndAHeight(float density, float bottom, float top, bool expected)
    => Assert.Equal(expected, new Air(Vector3.One, density, bottom, top).IsEnabled);

  [Theory]
  [InlineData(-0.01f)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void RefusesValuesThatMakeNoSense(float value) {
    var frame = new RenderFrame { Air = _air };
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.Air = _air with { Density = value });
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.Air = _air with { Color = _air.Color with { X = value } });
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.Air = _air with { Color = _air.Color with { Y = value } });
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.Air = _air with { Color = _air.Color with { Z = value } });
    Assert.Equal(_air, frame.Air);
  }

  [Theory]
  [InlineData(0, -0.01f)]
  [InlineData(float.NaN, 4)]
  [InlineData(0, float.NaN)]
  [InlineData(float.NegativeInfinity, 4)]
  [InlineData(0, float.PositiveInfinity)]
  public void RefusesHeightsThatAreNowhere(float bottom, float top)
    => Assert.Throws<ArgumentOutOfRangeException>(() =>
      new RenderFrame().Air = _air with { Bottom = bottom, Top = top });

  [Theory]
  [MemberData(nameof(Windows))]
  public void TheColumnsAreSquareAndGoBeyondTheScreen(int width, int height) {
    var aspect = width / (float)height;
    foreach (var projection in (Matrix4x4[])[Look(default).GetProjection(aspect), Perspective(aspect)]) {
      var grid = AirGrid.Create(Look(new Vector3(3.21f, 1, -7.65f)).View, projection);
      Assert.Equal(grid.Cell.X * aspect, grid.Cell.Y, 0.0001f);
      Assert.InRange(grid.Columns, 4u, 512u);
      Assert.InRange(grid.Rows, 4u, 99u);
      // The image is read between the centers of the columns, so half of one more is needed.
      var last = grid.First + new Vector2(grid.Columns, grid.Rows) * grid.Cell;
      Assert.True(grid.First.X + grid.Cell.X / 2 <= -1 && grid.First.Y + grid.Cell.Y / 2 <= -1);
      Assert.True(last.X - grid.Cell.X / 2 >= 1 && last.Y - grid.Cell.Y / 2 >= 1);
    }
  }

  [Fact]
  public void AZoomDoesNotChangeTheNumberOfColumns() {
    // An aspect with a whole number of columns, which rounding errors take to one side and to the other.
    for (var height = 7f; height < 16; height += 0.013f) {
      var grid = AirGrid.Create(Matrix4x4.Identity, Matrix4x4.CreateOrthographic(height * 4 / 3, height, 0.1f, 80));
      Assert.Equal((131u, 99u), (grid.Columns, grid.Rows));
    }
  }

  /// <summary>What does not move in the world cannot shimmer when the screen moves.</summary>
  [Fact]
  public void TheColumnsStayInTheWorldWhileTheCameraMoves() {
    const float ASPECT = 16 / 9f;
    var start = Look(new Vector3(20, 1, -30));
    var projection = start.GetProjection(ASPECT);
    var expected = GetPhase(start);
    for (var step = 1; step < 200; step++) {
      var camera = Look(start.Target + new Vector3(step * 0.0137f, step * 0.003f, step * -0.021f));
      var moved = Vector2.Abs(GetPhase(camera) - expected);
      // Almost one is the same as almost zero.
      moved = Vector2.Min(moved, Vector2.One - moved);
      Assert.InRange(moved.Length(), 0, 0.002f);
    }

    // Where a point of the world is inside of its column.
    Vector2 GetPhase(OrbitCamera camera) {
      var grid = AirGrid.Create(camera.View, projection);
      var clip = Vector4.Transform(start.Target, camera.View * projection);
      var place = (new Vector2(clip.X, clip.Y) - grid.First) / grid.Cell;
      return place - new Vector2(MathF.Floor(place.X), MathF.Floor(place.Y));
    }
  }

  [Theory]
  [MemberData(nameof(Windows))]
  public void APixelFindsItsOwnLine(int width, int height) {
    var aspect = width / (float)height;
    var camera = Look(new Vector3(3, 1, -2));
    foreach (var projection in (Matrix4x4[]) [
               camera.GetProjection(aspect), Perspective(aspect),
               Matrix4x4.CreateOrthographicOffCenter(-3, 9, -2, 5, 0.1f, 60)
             ])
      foreach (var resolution in (SceneResolution[]) [
                 SceneResolution.Window, SceneResolution.FromScale(0.3f),
                 SceneResolution.FromHeight(360, ImageFilter.Nearest)
               ]) {
        var area = SceneArea.Create(resolution, (uint)width, (uint)height);
        var frame = new RenderFrame { View = camera.View, Projection = projection, Air = _air };
        var grid = AirGrid.Create(frame.View, projection);
        var rays = AirRays.Create(frame.View, projection, grid);
        var air = AirUniforms.Create(frame, area, grid, rays);
        var drawn = frame.View * area.Adjust(projection);
        foreach (var point in (Vector3[])[new Vector3(3, 1, -2), new Vector3(4, 0, 1), new Vector3(-1, 3, -4)]) {
          var clip = Vector4.Transform(point, drawn);
          var pixel = new Vector2(clip.X / clip.W * 0.5f + 0.5f, 0.5f - clip.Y / clip.W * 0.5f) *
                      new Vector2(area.Width, area.Height);
          var place = pixel * new Vector2(air.Place.X, air.Place.Y) + new Vector2(air.Place.Z, air.Place.W);
          var depth = Vector4.Dot(new Vector4(point, 1), air.Plane);
          var start = rays.Start + rays.StartAcross * place.X + rays.StartUp * place.Y;
          var step = rays.Step + rays.StepAcross * place.X + rays.StepUp * place.Y;
          Assert.Equal(Vector3.Dot(camera.Target + camera.Direction * camera.Distance - point, camera.Direction), depth,
            0.001f);
          Assert.InRange(Vector3.Distance(point, start + step * depth), 0, 0.002f);
          // The same, only with the height, as the scene reads it.
          var height0 = Vector3.Dot(new Vector3(1, place.X, place.Y),
            new Vector3(air.Height.X, air.Height.Y, air.Height.Z));
          var slope = Vector3.Dot(new Vector3(1, place.X, place.Y), new Vector3(air.Slope.X, air.Slope.Y, air.Slope.Z));
          Assert.Equal(point.Y, height0 + slope * depth, 0.002f);
        }
      }
  }

  [Theory]
  [InlineData(0.1f, 80)]
  [InlineData(2, float.PositiveInfinity)]
  public void KnowsTheDistancesThatAreSeen(float closest, float farthest) {
    var frame = new RenderFrame {
      Projection = Matrix4x4.CreatePerspectiveFieldOfView(1, 1.6f, closest, farthest), Air = _air
    };
    var grid = AirGrid.Create(frame.View, frame.Projection);
    var air = AirUniforms.Create(frame, SceneArea.Create(SceneResolution.Window, 160, 100), grid,
      AirRays.Create(frame.View, frame.Projection, grid));
    Assert.Equal(closest, air.Height.W, 0.0001f);
    Assert.InRange(air.Slope.W, farthest * 0.99f, farthest * 1.01f);
    Assert.Equal(new Vector4(4, -1, 0, 0), air.Layer);
  }

  [Fact]
  public void PreparingTheAirTakesNoMemory() {
    var frame = new RenderFrame { Air = _air };
    var area = SceneArea.Create(SceneResolution.Window, 1600, 900);
    Prepare();
    var before = GC.GetAllocatedBytesForCurrentThread();
    for (var index = 0; index < 100; index++) Prepare();

    Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

    void Prepare() {
      frame.Air = _air;
      var grid = AirGrid.Create(frame.View, frame.Projection);
      _ = AirUniforms.Create(frame, area, grid, AirRays.Create(frame.View, frame.Projection, grid));
    }
  }

  private static OrbitCamera Look(Vector3 target)
    => new() { Target = target };

  private static Matrix4x4 Perspective(float aspect)
    => Matrix4x4.CreatePerspectiveFieldOfView(0.5f, aspect, 0.1f, 200);
}
