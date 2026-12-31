// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Text.Json;
using Sylphie.Animation;
using Sylphie.Assets;

namespace Prototype.Hd2d.Tests;

public sealed class PicturesTests {
  private const int WIDTH = 24;
  private const int HEIGHT = 40;

  /// <summary>Name of each view in the tags of the drawings.</summary>
  private readonly static string[] _names = ["front", "front-side", "side", "back-side", "back"];

  private readonly ImageData[] _sheets =
    [.. Pictures.Files.Select(file => ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, file)))];

  /// <summary>Everyone, from the five views.</summary>
  public static TheoryData<Person, View> People
    => new(from person in Enum.GetValues<Person>() from view in Enum.GetValues<View>() select (person, view));

  /// <summary>The body from the front has the size that was chosen for everyone, in the middle of the frame.</summary>
  [Theory]
  [InlineData(Person.Walker)]
  [InlineData(Person.FirstVillager)]
  [InlineData(Person.SecondVillager)]
  public void TheBodyHasItsSize(Person person)
    => Assert.Equal(new Rectangle(4, 5, 16, 35), GetBounds(person, Pictures.GetStand(person, View.Front).Sample(0)));

  /// <summary>Someone breathes and walks by a pixel up and down, and never leaves the ground.</summary>
  [Theory]
  [MemberData(nameof(People))]
  public void EveryFrameStandsOnItsLastRow(Person person, View view) {
    Assert.Equal(5, GetBounds(person, Pictures.GetStand(person, view).Sample(0)).Top);
    foreach (var source in GetFrames(person, view)) {
      var bounds = GetBounds(person, source);
      Assert.InRange(bounds.Top, 5, 6);
      Assert.Equal(HEIGHT, bounds.Bottom);
      // Something at the edge would be cut.
      Assert.True(bounds is { Left: > 0, Right: < WIDTH }, $"{bounds}");
    }
  }

  /// <summary>The head goes up and down, and never to a side.</summary>
  [Theory]
  [MemberData(nameof(People))]
  public void NoFrameMovesTheHeadToASide(Person person, View view) {
    var first = Pictures.GetStand(person, view).Sample(0);
    foreach (var source in GetFrames(person, view)) {
      var top = GetBounds(person, source).Top;
      for (var y = 0; y < 14; y++)
        for (var x = 0; x < WIDTH; x++)
          Assert.Equal(GetPixel(person, first, x, 5 + y), GetPixel(person, source, x, top + y));
    }
  }

  /// <summary>Who stands breathes with the body, and the feet stay.</summary>
  [Theory]
  [MemberData(nameof(People))]
  public void TheFeetOfWhoStandsDoNotMove(Person person, View view) {
    var frames = Sample(Pictures.GetStand(person, view));
    Assert.Equal(2, frames.Length);
    for (var y = HEIGHT - 6; y < HEIGHT; y++)
      for (var x = 0; x < WIDTH; x++)
        Assert.Equal(GetPixel(person, frames[0], x, y), GetPixel(person, frames[1], x, y));
  }

  /// <summary>
  ///   The cap is at the same place in every view, so that the head does not jump while the camera turns.
  /// </summary>
  [Fact]
  public void TheCapDoesNotMove() {
    var front = Pictures.GetStand(Person.Walker, View.Front).Sample(0);
    Assert.All(Enum.GetValues<View>(), view =>
    {
      var source = Pictures.GetStand(Person.Walker, view).Sample(0);
      for (var y = 5; y < 11; y++)
        for (var x = 0; x < WIDTH; x++)
          Assert.Equal(GetPixel(Person.Walker, front, x, y), GetPixel(Person.Walker, source, x, y));
    });
  }

  /// <summary>The two steps are different drawings, and so are the moments between them.</summary>
  [Fact]
  public void EveryFrameOfTheWalkIsDifferent()
    => Assert.All(Enum.GetValues<View>(),
      view => Assert.Equal(4,
        Sample(Pictures.GetWalk(view)).Select(GetDrawing).Distinct(StringComparer.Ordinal).Count()));

  [Fact]
  public void EveryPlantStandsOnItsLastRow() {
    var sheet = _sheets[Pictures.PLANTS];
    var (width, height) = ((int)Pictures.PlantPixels.X, (int)Pictures.PlantPixels.Y);
    Assert.Equal((width * 4, height * 4), (sheet.Width, sheet.Height));
    Assert.All(Enum.GetValues<PlantKind>(), kind =>
    {
      var source = Pictures.GetPlant(kind);
      var (left, top) = ((int)(source.X * sheet.Width), (int)(source.Y * sheet.Height));
      Assert.Contains(Enumerable.Range(0, width), x => IsDrawn(x, height - 1));
      // Something at the edge would be cut.
      Assert.DoesNotContain(Enumerable.Range(0, height), y => IsDrawn(0, y) || IsDrawn(width - 1, y));
      Assert.DoesNotContain(Enumerable.Range(0, width), x => IsDrawn(x, 0));

      bool IsDrawn(int x, int y) {
        return sheet.Pixels[((top + y) * sheet.Width + left + x) * 4 + 3] > 0;
      }
    });
  }

  [Fact]
  public void HasOnlyTheColorsOfThePalette() {
    var palette = File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Assets", "village.gpl"))
      .Where(line => line.Length > 0 && (char.IsDigit(line[0]) || line[0] == ' '))
      .Select(line => line.Split((char[])[' ', '\t'], StringSplitOptions.RemoveEmptyEntries))
      .Select(parts => (byte.Parse(parts[0]), byte.Parse(parts[1]), byte.Parse(parts[2]))).ToHashSet();
    Assert.NotEmpty(palette);
    var models = new[] { "grass", "street", "stone", "buildings" }.Select(name
      => ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "Models", $"{name}.png")));
    foreach (var sheet in _sheets.Concat(models))
      for (var index = 0; index < sheet.Pixels.Length; index += 4) {
        var pixel = sheet.Pixels.AsSpan(index, 4);
        Assert.True(pixel[3] is 0 or 255, "The edge of a drawing must be hard.");
        if (pixel[3] == 255) { Assert.Contains((pixel[0], pixel[1], pixel[2]), palette); }
      }
  }

  /// <summary>Each part has all of its drawing, and empty pixels around it, so none shows a piece of another one.</summary>
  [Fact]
  public void EveryPartOfTheEffectsIsAlone() {
    var sheet = _sheets[Pictures.EFFECTS];
    var drawn = 0;
    foreach (var part in Enum.GetValues<EffectPart>()) {
      var pixels = Pictures.GetPartPixels(part);
      var source = Pictures.GetPart(part);
      Assert.Equal(pixels.X, source.X * sheet.Width, 0.001f);
      Assert.Equal(pixels.Bottom, source.Bottom * sheet.Height, 0.001f);
      var around = Rectangle.Inflate(pixels, 1, 1);
      Assert.True(new Rectangle(0, 0, sheet.Width, sheet.Height).Contains(around));
      var bounds = Rectangle.Empty;
      for (var y = around.Top; y < around.Bottom; y++)
        for (var x = around.Left; x < around.Right; x++)
          if (sheet.Pixels[(y * sheet.Width + x) * 4 + 3] > 0) {
            var pixel = new Rectangle(x, y, 1, 1);
            bounds = bounds.IsEmpty ? pixel : Rectangle.Union(bounds, pixel);
            drawn++;
          }

      Assert.Equal(pixels, bounds);
    }

    Assert.Equal(sheet.Pixels.Where((_, index) => index % 4 == 3).Count(alpha => alpha > 0), drawn);
  }

  [Fact]
  public void TheFlameIsTheOneOfTheDrawing() {
    var sheet = _sheets[Pictures.FLAME];
    Assert.Equal(((int)Pictures.FlamePixels.X * 8, (int)Pictures.FlamePixels.Y), (sheet.Width, sheet.Height));
    using var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,
      Path.ChangeExtension(Pictures.Files[Pictures.FLAME], ".json"))));
    var frames = file.RootElement.GetProperty("frames").EnumerateArray().ToArray();
    var time = 0f;
    foreach (var frame in frames) {
      var seconds = frame.GetProperty("duration").GetInt32() / 1000f;
      var source = Pictures.Flame.Sample(time + seconds / 2);
      Assert.Equal(frame.GetProperty("frame").GetProperty("x").GetInt32(), source.X * sheet.Width, 0.001f);
      time += seconds;
    }

    Assert.Equal(time, Pictures.Flame.Seconds, 0.0001f);
  }

  /// <summary>The drawings say how long each frame appears, and the clips must say the same.</summary>
  [Theory]
  [MemberData(nameof(People))]
  public void TheClipsHaveTheTimesOfTheDrawings(Person person, View view) {
    var file = Path.ChangeExtension(Pictures.Files[Pictures.GetFile(person)], ".json");
    using var sheet = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)));
    var name = _names[(int)view];
    switch (person) {
      case Person.Walker:
        Check($"{name}-stand", Pictures.GetStand(person, view));
        Check($"{name}-walk", Pictures.GetWalk(view));
        break;
      case Person.FirstVillager:
        Check($"first-{name}-stand", Pictures.GetStand(person, view));
        break;
      case Person.SecondVillager:
        Check($"second-{name}-stand", Pictures.GetStand(person, view));
        break;
      default:
        throw new ArgumentOutOfRangeException(nameof(person));
    }

    void Check(string expected, FrameClip clip) {
      var frames = sheet.RootElement.GetProperty("frames");
      var tag = Assert.Single(sheet.RootElement.GetProperty("meta").GetProperty("frameTags").EnumerateArray(),
        tag => tag.GetProperty("name").ValueEquals(expected));
      var time = 0f;
      for (var index = tag.GetProperty("from").GetInt32(); index <= tag.GetProperty("to").GetInt32(); index++) {
        var place = frames[index].GetProperty("frame");
        var seconds = frames[index].GetProperty("duration").GetInt32() / 1000f;
        Assert.Equal((place.GetProperty("x").GetInt32(), place.GetProperty("y").GetInt32()),
          GetOrigin(person, clip.Sample(time + seconds / 2)));
        time += seconds;
      }

      Assert.Equal(time, clip.Seconds, 0.0001f);
    }
  }

  /// <summary>A pixel is as tall as it is wide on the screen, for a camera that looks down by 30 degrees.</summary>
  [Fact]
  public void TheSizeCompensatesTheCamera() {
    var size = Pictures.GetSize(Pictures.CharacterPixels, new Vector3(0, 0.5f, MathF.Sqrt(0.75f)));
    Assert.Equal(1.2f, size.X, 0.001f);
    Assert.Equal(2.309f, size.Y, 0.001f);
  }

  private static IEnumerable<RectangleF> GetFrames(Person person, View view)
    => person is Person.Walker
      ? [.. Sample(Pictures.GetStand(person, view)), .. Sample(Pictures.GetWalk(view))]
      : Sample(Pictures.GetStand(person, view));

  /// <summary>Returns each frame of a clip once.</summary>
  private static RectangleF[] Sample(FrameClip clip)
    => [.. Enumerable.Range(0, (int)(clip.Seconds / 0.01f)).Select(step => clip.Sample(step * 0.01f)).Distinct()];

  private (int X, int Y) GetOrigin(Person person, RectangleF source) {
    var sheet = _sheets[Pictures.GetFile(person)];
    return ((int)MathF.Round(source.X * sheet.Width), (int)MathF.Round(source.Y * sheet.Height));
  }

  private Color GetPixel(Person person, RectangleF source, int x, int y) {
    var sheet = _sheets[Pictures.GetFile(person)];
    var (left, top) = GetOrigin(person, source);
    var pixel = sheet.Pixels.AsSpan(((top + y) * sheet.Width + left + x) * 4, 4);
    return Color.FromArgb(pixel[3], pixel[0], pixel[1], pixel[2]);
  }

  private string GetDrawing(RectangleF source)
    => string.Join(' ',
      from y in Enumerable.Range(0, HEIGHT)
      from x in Enumerable.Range(0, WIDTH)
      select GetPixel(Person.Walker, source, x, y).ToArgb());

  private Rectangle GetBounds(Person person, RectangleF source) {
    var (left, top, right, bottom) = (WIDTH, HEIGHT, 0, 0);
    for (var y = 0; y < HEIGHT; y++)
      for (var x = 0; x < WIDTH; x++)
        if (GetPixel(person, source, x, y).A > 0) {
          (left, top) = (Math.Min(left, x), Math.Min(top, y));
          (right, bottom) = (Math.Max(right, x + 1), Math.Max(bottom, y + 1));
        }

    return Rectangle.FromLTRB(left, top, right, bottom);
  }
}
