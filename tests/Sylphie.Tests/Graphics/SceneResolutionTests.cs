// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class SceneResolutionTests {
  /// <summary>Usual, odd, wide, tall, and tiny windows.</summary>
  public static TheoryData<int, int> Windows
    => new() {
      { 1920, 1080 }, { 1601, 901 }, { 1366, 768 }, { 3440, 1440 }, { 1080, 1920 }, { 1279, 719 }, { 17, 9 }, { 1, 1 }
    };

  private static SceneResolution[] Resolutions
    => [
      SceneResolution.Window, SceneResolution.FromScale(0.75f), SceneResolution.FromScale(0.5f),
      SceneResolution.FromScale(1 / 3f, ImageFilter.Nearest), SceneResolution.FromHeight(360),
      SceneResolution.FromHeight(360, ImageFilter.Nearest), SceneResolution.FromHeight(7, ImageFilter.Nearest)
    ];

  [Fact]
  public void AFrameStartsWithTheWindowAndKeepsWhatItReceives() {
    var frame = new RenderFrame();
    Assert.Equal(SceneResolution.Window, frame.Resolution);
    Assert.Equal(default, SceneResolution.Window);
    frame.Resolution = SceneResolution.FromHeight(360, ImageFilter.Nearest);
    frame.Clear();
    Assert.Equal(SceneResolution.FromHeight(360, ImageFilter.Nearest), frame.Resolution);
  }

  [Fact]
  public void RemembersWhatWasAskedFor() {
    var scale = SceneResolution.FromScale(0.5f, ImageFilter.Nearest);
    var height = SceneResolution.FromHeight(360);
    Assert.Equal((0.5f, null, ImageFilter.Nearest), (scale.Scale, scale.Height, scale.Filter));
    Assert.Equal((null, 360, ImageFilter.Linear), (height.Scale, height.Height, height.Filter));
  }

  [Theory]
  [InlineData(0)]
  [InlineData(-0.5f)]
  [InlineData(1.01f)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void RefusesScalesThatMakeNoSense(float scale)
    => Assert.Throws<ArgumentOutOfRangeException>(() => SceneResolution.FromScale(scale));

  [Fact]
  public void RefusesOtherValuesThatMakeNoSense() {
    Assert.Throws<ArgumentOutOfRangeException>(() => SceneResolution.FromHeight(0));
    Assert.Throws<ArgumentOutOfRangeException>(() => SceneResolution.FromHeight(-1));
    Assert.Throws<ArgumentOutOfRangeException>(() => SceneResolution.FromHeight(360, (ImageFilter)2));
    Assert.Throws<ArgumentOutOfRangeException>(() => SceneResolution.FromScale(1, (ImageFilter)2));
    Assert.Throws<ArgumentOutOfRangeException>(() => SceneResolution.Window.GetSize(0, 1));
    Assert.Throws<ArgumentOutOfRangeException>(() => SceneResolution.Window.GetSize(1, 0));
  }

  [Theory]
  [InlineData(1920, 1080, 0.5f, 960, 540)]
  [InlineData(1600, 900, 0.8f, 1280, 720)]
  [InlineData(1601, 901, 0.5f, 801, 451)]
  [InlineData(3840, 2160, 0.75f, 2880, 1620)]
  [InlineData(1920, 1080, 1, 1920, 1080)]
  [InlineData(2, 2, 0.001f, 1, 1)]
  public void AScaleIsAPartOfTheWindow(int width, int height, float scale, int expectedWidth, int expectedHeight)
    => Assert.Equal((expectedWidth, expectedHeight), SceneResolution.FromScale(scale).GetSize(width, height));

  [Theory]
  [InlineData(1920, 1080, 720, 1280, 720)]
  [InlineData(1366, 768, 360, 641, 360)]
  [InlineData(1080, 1920, 360, 203, 360)]
  [InlineData(1600, 900, 1080, 1600, 900)]
  [InlineData(1600, 900, 900, 1600, 900)]
  public void AHeightDecidesTheWidth(int width, int height, int asked, int expectedWidth, int expectedHeight)
    => Assert.Equal((expectedWidth, expectedHeight), SceneResolution.FromHeight(asked).GetSize(width, height));

  /// <summary>The scene never has fewer pixels than what was asked for, and each one is a square of whole pixels.</summary>
  [Theory]
  [InlineData(1920, 1080, 640, 360, 3)]
  [InlineData(1600, 900, 800, 450, 2)]
  [InlineData(3840, 2160, 640, 360, 6)]
  [InlineData(1601, 901, 801, 451, 2)]
  [InlineData(1366, 768, 683, 384, 2)]
  [InlineData(1280, 719, 1280, 719, 1)]
  public void LargePixelsHaveAWholeSize(int width, int height, int expectedWidth, int expectedHeight, int size) {
    var area = SceneArea.Create(SceneResolution.FromHeight(360, ImageFilter.Nearest), (uint)width, (uint)height);
    Assert.Equal(((uint)expectedWidth, (uint)expectedHeight), (area.Width, area.Height));
    Assert.Equal(1f / size, area.Scale);
  }

  [Theory]
  [InlineData(1 / 2f, 2)]
  [InlineData(1 / 3f, 3)]
  [InlineData(1 / 7f, 7)]
  [InlineData(0.4f, 2)]
  [InlineData(0.75f, 1)]
  public void AScaleAlsoGivesLargePixelsAWholeSize(float scale, int size)
    => Assert.Equal(1f / size,
      SceneArea.Create(SceneResolution.FromScale(scale, ImageFilter.Nearest), 2100, 2100).Scale);

  /// <summary>Then the renderer draws as if nothing had been asked for.</summary>
  [Fact]
  public void TheSizeOfTheWindowIsNotStretched() {
    foreach (var resolution in (SceneResolution[]) [
               SceneResolution.Window, SceneResolution.FromScale(1), SceneResolution.FromScale(1, ImageFilter.Nearest),
               SceneResolution.FromScale(0.9999f), SceneResolution.FromHeight(901),
               SceneResolution.FromHeight(5000, ImageFilter.Nearest),
               SceneResolution.FromHeight(451, ImageFilter.Nearest)
             ]) {
      var area = SceneArea.Create(resolution, 1601, 901);
      Assert.Equal(new SceneArea(1601, 901, Vector2.One, 1), area);
      Assert.False(area.IsStretched);
    }
  }

  [Theory]
  [MemberData(nameof(Windows))]
  public void ThePartThatIsNotShownIsLessThanAPixel(int width, int height) {
    foreach (var resolution in Resolutions) {
      var area = SceneArea.Create(resolution, (uint)width, (uint)height);
      Assert.InRange(area.Width, 1u, (uint)width);
      Assert.InRange(area.Height, 1u, (uint)height);
      Assert.InRange(area.Width * (1 - area.Shown.X), 0, 1);
      Assert.InRange(area.Height * (1 - area.Shown.Y), 0, 1);
      // The pixels are square: the same number of them for each pixel of the window on both axes.
      Assert.Equal(width * area.Scale, area.Width * area.Shown.X, 0.01f);
      Assert.Equal(height * area.Scale, area.Height * area.Shown.Y, 0.01f);
    }
  }

  /// <summary>So what the camera finds under the pointer is what is seen there.</summary>
  [Theory]
  [MemberData(nameof(Windows))]
  public void APointStaysAtTheSamePlaceOfTheWindow(int width, int height) {
    var aspect = width / (float)height;
    var camera = new OrbitCamera { Target = new Vector3(3, 1, -2) };
    var perspective = Matrix4x4.CreatePerspectiveFieldOfView(1, aspect, 0.1f, 100);
    foreach (var projection in (Matrix4x4[])[camera.GetProjection(aspect), perspective])
      foreach (var resolution in Resolutions) {
        var area = SceneArea.Create(resolution, (uint)width, (uint)height);
        foreach (var place in (Vector2[]) [
                   new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0.97f, 0.31f),
                   new Vector2(0.08f, 0.88f)
                 ]) {
          var point = camera.GetRay(place, aspect).HitPlane(0)!.Value;
          var expected = Find(point, projection);
          // What the window shows at a place is that part of what is shown of the scene.
          var found = Find(point, area.Adjust(projection)) / area.Shown;
          Assert.Equal(expected.X, found.X, 0.0001f);
          Assert.Equal(expected.Y, found.Y, 0.0001f);
          if (projection != perspective) { Assert.Equal(place.X, found.X, 0.0001f); }
        }
      }

    Vector2 Find(Vector3 point, Matrix4x4 projection) {
      var clip = Vector4.Transform(point, camera.View * projection);
      return new Vector2(clip.X / clip.W * 0.5f + 0.5f, 0.5f - clip.Y / clip.W * 0.5f);
    }
  }

  [Fact]
  public void AnExactDivisionKeepsTheProjection() {
    var projection = new OrbitCamera().GetProjection(16 / 9f);
    var exact = SceneArea.Create(SceneResolution.FromHeight(360, ImageFilter.Nearest), 1920, 1080);
    var cut = SceneArea.Create(SceneResolution.FromHeight(360, ImageFilter.Nearest), 1601, 901);
    Assert.Equal(projection, exact.Adjust(projection));
    Assert.NotEqual(projection, cut.Adjust(projection));
  }

  /// <summary>The occlusion reads the depth that was drawn, so both need the same projection.</summary>
  [Fact]
  public void TheEffectsUseTheProjectionOfTheScene() {
    var frame = new RenderFrame { Projection = new OrbitCamera().GetProjection(16 / 9f) };
    var before = frame.Projection;
    var drawn = SceneArea.Create(SceneResolution.FromScale(0.5f), 1601, 901).Adjust(frame.Projection);
    var uniforms = PostUniforms.Create(frame, drawn);
    Assert.Equal(drawn, uniforms.Projection);
    Assert.True(Matrix4x4.Invert(drawn, out var inverse));
    Assert.Equal(inverse, uniforms.InverseProjection);
    Assert.Equal(before, frame.Projection);
  }
}
