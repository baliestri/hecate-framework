// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Assets;
using Sylphie.Engine;

namespace Prototype.Images.Tests;

public sealed class PicturesTests {
  [Fact]
  public void EachPictureHasAFile() {
    Assert.Equal(Enum.GetValues<Picture>().Length, Pictures.Files.Count);
    Assert.All(Pictures.Files, picture => Load(picture.File));
  }

  /// <summary>If a frame ended above the others, the traveler would leave the ground at each step.</summary>
  [Fact]
  public void TheFeetTouchTheEndOfEveryFrame() {
    var image = Load("traveler.png");
    foreach (var clip in new[] { Pictures.Walk, Pictures.Stand })
      for (var seconds = 0f; seconds < clip.Seconds; seconds += 0.05f) {
        var frame = clip.Sample(seconds);
        var bottom = (int)MathF.Round(frame.Bottom * image.Height) - 1;
        Assert.True(HasColor(image, frame, bottom), $"The frame at {seconds} does not reach its last row.");
      }
  }

  [Fact]
  public void EveryPlantAndChestStandsOnTheEndOfItsPart() {
    var plants = Load("plants.png");
    for (var index = 0; index < 3; index++)
      Assert.True(HasColor(plants, Pictures.GetPlant(index), plants.Height - 1));

    var chest = Load("chest.png");
    for (var seconds = 0f; seconds < Pictures.Open.Seconds; seconds += 0.05f)
      Assert.True(HasColor(chest, Pictures.Open.Sample(seconds), chest.Height - 1));
  }

  [Fact]
  public void TheSizesAreTheOnesOfTheFiles() {
    AssertPixels("traveler.png", Pictures.Walk.Sample(0), Pictures.TravelerPixels);
    AssertPixels("plants.png", Pictures.GetPlant(0), Pictures.PlantPixels);
    AssertPixels("chest.png", Pictures.Open.Sample(0), Pictures.ChestPixels);
    AssertPixels("parts.png", new RectangleF(0, 0, 1, 1), Pictures.PartsPixels);

    static void AssertPixels(string file, RectangleF source, Vector2 pixels) {
      var image = Load(file);
      Assert.Equal(pixels, new Vector2(source.Width * image.Width, source.Height * image.Height));
    }
  }

  [Fact]
  public void AMirrorShowsTheSamePart() {
    var source = new RectangleF(0.25f, 0.5f, 0.25f, 0.5f);
    var mirrored = Pictures.Mirror(source);
    Assert.Equal((0.5f, 0.25f), (mirrored.Left, mirrored.Right));
    Assert.Equal(source, Pictures.Mirror(mirrored));
  }

  /// <summary>A pixel of the image must be as tall as it is wide on the screen, in every view.</summary>
  [Fact]
  public void ThePixelsOfWhatStandsAreSquareOnTheScreen() {
    var camera = new OrbitCamera();
    for (var turn = 0; turn < 4; turn++) {
      var height = Pictures.GetHeight(2, Pictures.TravelerPixels, camera.Direction);
      var feet = camera.Project(Vector3.Zero, 1);
      var head = camera.Project(new Vector3(0, height, 0), 1);
      var side = camera.Project(camera.Right * 2, 1);
      Assert.Equal((side.X - feet.X) / 16, (feet.Y - head.Y) / 24, 0.0001f);
      camera.Turn(1);
      camera.Update(10);
    }
  }

  /// <summary>The height does not follow the screen, so only the center is exact. The limit is the one of the wiki.</summary>
  [Theory]
  [InlineData(0.5f, 0)]
  [InlineData(0, 0.101f)]
  [InlineData(1, -0.101f)]
  public void WithAPerspectiveThePixelsAreSquareAtTheCenter(float row, float error) {
    const float SMALL = 0.02f;
    var camera = new PerspectiveCamera();
    var ray = camera.GetRay(new Vector2(0.5f, row), 1);
    var place = ray.Origin - ray.Direction * (ray.Origin.Y / ray.Direction.Y);
    var height = Pictures.GetHeight(SMALL, Pictures.TravelerPixels, camera.Direction);
    var feet = camera.Project(place, 1)!.Value;
    var head = camera.Project(place + new Vector3(0, height, 0), 1)!.Value;
    var side = camera.Project(place + camera.Right * SMALL, 1)!.Value;
    Assert.Equal(1 + error, (feet.Y - head.Y) / 24 / ((side.X - feet.X) / 16), 0.005f);
  }

  [Fact]
  public void FromAboveTheHeightStaysFinite()
    => Assert.Equal(3, Pictures.GetHeight(2, Pictures.TravelerPixels, Vector3.UnitY));

  private static ImageData Load(string file)
    => ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", file));

  private static bool HasColor(ImageData image, RectangleF source, int row) {
    var first = (int)MathF.Round(source.X * image.Width);
    var end = (int)MathF.Round(source.Right * image.Width);
    return Enumerable.Range(first, end - first)
      .Any(column => image.Pixels[(row * image.Width + column) * 4 + 3] == 255);
  }
}
