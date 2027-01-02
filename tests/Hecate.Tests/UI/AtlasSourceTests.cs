// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Hecate.Assets;
using Hecate.UI;

namespace Hecate.Tests.UI;

/// <summary>Fonts and images that a game gives to the atlas, in place of files of the disk.</summary>
public sealed class AtlasSourceTests {
  private const string FILE = "VarelaRound-Regular.ttf";
  private const float REACH = 4;
  private const int ACCENT = 0x301;
  private const int LETTER = 'a';
  private const int LINE = '_';
  private const int SPACE = ' ';
  private const int STAR = '★';
  private const int SWORD = 0x1F5E1;

  /// <summary>Names that are not files anywhere.</summary>
  private readonly static FontFace _face = new("pack://body", 24);

  private readonly static ImageFile _sword = new("inventory:sword");
  private readonly static byte[] _font = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, FILE));
  private readonly List<float> _sizes = [];

  public static TheoryData<string, FontData> WrongFonts {
    get
    {
      var font = Load(24);
      var letter = font.Glyphs[LETTER];
      var image = font.Image;
      return new TheoryData<string, FontData> {
        { "no image", font with { Image = null! } },
        { "no pixels", font with { Image = image with { Pixels = null! } } },
        { "no characters", font with { Glyphs = null! } },
        { "few pixels", font with { Image = image with { Height = image.Height + 1 } } }, {
          "more pixels than an integer counts", font with { Image = image with { Width = 1 << 16, Height = 1 << 16 } }
        },
        { "no size", font with { Size = 0 } },
        { "endless size", font with { Size = float.PositiveInfinity } },
        { "no line", font with { LineHeight = 0 } },
        { "wrong line", font with { LineHeight = float.NaN } },
        { "wrong ascent", font with { Ascent = float.NaN } },
        { "no question mark", font with { Glyphs = font.Glyphs.Where(glyph => glyph.Key != '?').ToDictionary() } },
        { "outside", With(letter with { Source = letter.Source with { X = image.Width - 1 } }) },
        { "above", With(letter with { Source = letter.Source with { Y = -1 } }) },
        { "negative", With(letter with { Source = letter.Source with { Width = -1 } }) },
        { "between pixels", With(letter with { Source = letter.Source with { X = letter.Source.X + 0.5f } }) },
        { "wrong place", With(letter with { Source = letter.Source with { X = float.NaN } }) },
        { "wrong offset", With(letter with { Offset = new Vector2(0, float.NegativeInfinity) }) },
        { "wrong advance", With(letter with { Advance = float.NaN }) },
        { "nothing solid", font with { Image = image with { Pixels = Paint(image, 0) } } },
        { "solid, but not white", font with { Image = image with { Pixels = Paint(image, 254) } } }
      };

      FontData With(Glyph glyph) {
        return font with { Glyphs = new Dictionary<int, Glyph>(font.Glyphs) { [LETTER] = glyph } };
      }
    }
  }

  public static TheoryData<string, ImageData> WrongImages
    => new() {
      { "no pixels", new ImageData(1, 1, null!) },
      { "no width", new ImageData(0, 1, []) },
      { "negative", new ImageData(-1, -1, new byte[4]) },
      { "few pixels", new ImageData(2, 1, new byte[4]) },
      { "more pixels than an integer counts", new ImageData(1 << 15, 1 << 15, []) }
    };

  [Fact]
  public void AnInterfaceNeedsNoFile() {
    ImageFile[] images = [_sword, .. PromptSymbols.Default.Images, .. PromptFrames.Images];
    List<ImageFile> asked = [];
    var atlas = new Atlas([_face, _face with { Size = 40 }, _face], [.. images, _sword], GetFont, file =>
    {
      asked.Add(file);
      return Square(16, (byte)asked.Count);
    });
    Assert.Equal(images, asked);
    Assert.Empty(_sizes);
    Assert.True(atlas.Update(1080, 0));
    Assert.False(atlas.Update(1080, 1));
    Assert.Equal([24, 40], _sizes);
    Resize(atlas, 2160);
    Assert.Equal([24, 40, 48, 80], _sizes);
    Assert.Equal(images.Length, asked.Count);
    Assert.All(images.Index(), image =>
    {
      var source = atlas.GetImage(image.Item).Source;
      var value = (byte)(image.Index + 1);
      Assert.Equal<byte>([value, value, value, 255], GetPixel(atlas.Image, source.X, source.Y));
    });
  }

  [Theory]
  [InlineData(720)]
  [InlineData(1080)]
  [InlineData(2160)]
  public void TheSameContentGivesTheSamePixels(float height) {
    var image = PromptFrames.Images[0];
    var content = ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, image.Path));
    FontFace[] faces = [new(FILE, 24), new(FILE, 40) { Reach = REACH }];
    var disk = new Atlas(faces, [image]);
    Atlas[] others = [
      new(faces, [image], GetFont, _ => content), new(faces, [image], GetFont),
      new(faces, [image], getImage: _ => content)
    ];
    disk.Update(height, 0);
    Assert.All(others, atlas =>
    {
      atlas.Update(height, 0);
      Assert.Equal(disk.Image.Pixels, atlas.Image.Pixels);
    });
  }

  [Fact]
  public void AGameMayHaveItsOwnCharacters() {
    var font = Load(24);
    var star = new Glyph(font.Glyphs[LETTER].Source, new Vector2(1, -9), 31);
    var own = font with { Glyphs = new Dictionary<int, Glyph>(font.Glyphs) { [STAR] = star, [SWORD] = star } };
    var quads = Draw(CreateAtlas((_, _) => own), () => Compose.Text("★🗡a"));
    Assert.Equal((1, 32, 62 + font.Glyphs[LETTER].Offset.X), (quads[0].Area.X, quads[1].Area.X, quads[2].Area.X));
    Assert.Equal(quads[0].Source, quads[2].Source);
  }

  /// <summary>Spaces have no area, and the marks that go over a letter do not advance.</summary>
  [Fact]
  public void ACharacterMayBeEmptyOrNotAdvance() {
    var font = Load(24);
    var own = font with {
      Glyphs = new Dictionary<int, Glyph>(font.Glyphs) {
        [SPACE] = new(default, default, 6), [ACCENT] = font.Glyphs[LETTER] with { Advance = 0 },
        [LINE] = new(new RectangleF(4, 4, 5, 0), default, 5)
      }
    };
    var atlas = CreateAtlas((_, _) => own, REACH);
    Assert.Equal(font.Glyphs[LETTER].Advance + 11, atlas.GetFont(atlas.DefaultFace).Measure("a\u0301 _"), 0.001f);
    var outlined = Draw(atlas, () => Compose.Text("_").Style(new Style { TextOutline = new Outline(0, 1) }));
    Assert.Empty(outlined);
  }

  [Theory]
  [InlineData(48)]
  [InlineData(24)]
  [InlineData(12)]
  [InlineData(31)]
  public void AnotherSizeTakesTheSameSpace(float drawn) {
    var (exact, other) = (CreateAtlas(GetFont), CreateAtlas((_, _) => Load(drawn)));
    var (expected, font) = (exact.DefaultFont, other.DefaultFont);
    Assert.Equal(expected.LineHeight, font.LineHeight, 0.01f);
    Assert.Equal(expected.Measure("Some words"), font.Measure("Some words"), 0.01f);
    Assert.Equal(expected.Wrap("Some words in a few lines", 90), font.Wrap("Some words in a few lines", 90));
    Assert.Equal(drawn, font.Data.Size);
    AssertNear(Draw(exact, Write), Draw(other, Write), GetTolerance(drawn));

    static Element Write() {
      return Compose.Column(Compose.Text("Some words in a few lines").Width(90), TestScreen.Box(5, 5));
    }
  }

  [Theory]
  [InlineData(48)]
  [InlineData(12)]
  public void AnImageInATextStaysOnTheBaseline(float drawn) {
    AssertNear(Draw(CreateAtlas(GetFont), Write), Draw(CreateAtlas((_, _) => Load(drawn)), Write), GetTolerance(drawn));

    static Element Write() {
      return Compose.RichText(new TextRun[] { "H", _sword, "H and", _sword });
    }
  }

  [Theory]
  [InlineData(48)]
  [InlineData(12)]
  public void TheCaretFollowsTheText(float drawn) {
    AssertNear(Write(CreateAtlas(GetFont)), Write(CreateAtlas((_, _) => Load(drawn))), GetTolerance(drawn));

    static IReadOnlyList<UiQuad> Write(Atlas atlas) {
      var editor = new LineEditor(50);
      editor.Insert("A name that does not fit");
      for (var index = 0; index < 4; index++) editor.MoveBack();

      var canvas = new Canvas(atlas);
      canvas.Begin(new Vector2(500, 500));
      editor.Draw(canvas, atlas.DefaultFont, new RectangleF(10, 20, 120, 40), TextLook.Default, 1, 1, true);
      return canvas.Quads;
    }
  }

  /// <summary>The second height is the one of a window that is still changing, before the fonts are drawn again.</summary>
  [Theory]
  [InlineData(48, 1080)]
  [InlineData(48, 2160)]
  [InlineData(48, 540)]
  [InlineData(12, 1080)]
  [InlineData(12, 2160)]
  [InlineData(12, 540)]
  public void OutlinesAndShadowsHaveTheSameSizeInTheWindow(float drawn, float height) {
    var (exact, other) = (CreateAtlas(GetFont, REACH), CreateAtlas((_, _) => Load(drawn), REACH));
    Assert.False(exact.Update(height, 0));
    Assert.False(other.Update(height, 0));
    var stretch = height / 1080;
    var (expected, actual) = (Draw(exact, Write, height), Draw(other, Write, height));
    Assert.Equal(expected.Length, actual.Length);
    foreach (var (one, two) in expected.Zip(actual)) {
      Assert.Equal((one.Spread, one.Blur, one.Offset), (two.Spread, two.Blur, two.Offset));
      Assert.Equal(one.Range, two.Range, 0.001f);
    }

    var (around, letter) = (actual[0].Area, actual[^1].Area);
    var margin = (around.Width - letter.Width) / 2;
    AssertNear(RectangleF.Inflate(letter, margin, margin), around, 0.01f);
    // Room for the reach and for a pixel of soft edge, rounded to whole pixels of the image.
    Assert.InRange(margin, (REACH + 1) * stretch - 0.001f, (REACH + 1 + 2 * MathF.Max(1, 24 / drawn)) * stretch);

    static Element Write() {
      return Compose.Text("a").Style(new Style {
        TextOutline = new Outline(0xFF0000, 2), TextShadow = new Shadow(0x0000FF, 2, Spread: 1)
      });
    }
  }

  /// <summary>In a small window, an outline still has a whole pixel of it, and not of the image of the font.</summary>
  [Fact]
  public void TheLeastReachIsAPixelOfTheWindow() {
    var (exact, other) = (Create((_, size) => Load(size)), Create((_, _) => Load(96)));
    Assert.Equal(exact.DefaultFont.Range, other.DefaultFont.Range * other.DefaultFont.Ratio, 0.001f);

    static Atlas Create(Func<FontFace, float, FontData> getFont) {
      var atlas = new Atlas([_face with { Reach = 0.5f }], [], getFont);
      atlas.Update(540, 0);
      return atlas;
    }
  }

  [Theory]
  [MemberData(nameof(WrongFonts), DisableDiscoveryEnumeration = true)]
  public void AFontThatCannotBeUsedSaysItsName(string reason, FontData font) {
    Assert.NotEmpty(reason);
    // The first font is right, because the order must not matter.
    var atlas = new Atlas([new FontFace("right", 24), _face], [], (face, size) => face == _face ? font : Load(size));
    var error = Assert.Throws<AssetException>(() => atlas.Update(1080, 0));
    Assert.Contains($"'{_face.Path}'", error.Message, StringComparison.Ordinal);
    Assert.Throws<InvalidOperationException>(() => atlas.Image);
  }

  [Fact]
  public void OnlyAReachNeedsAQuestionMarkWithSomethingToDraw() {
    var font = Load(24);
    var own = font with { Glyphs = new Dictionary<int, Glyph>(font.Glyphs) { ['?'] = new(default, default, 6) } };
    CreateAtlas((_, _) => own);
    Assert.Throws<AssetException>(() => CreateAtlas((_, _) => own, REACH));
  }

  [Theory]
  [MemberData(nameof(WrongImages), DisableDiscoveryEnumeration = true)]
  public void AnImageThatCannotBeUsedSaysItsName(string reason, ImageData image) {
    Assert.NotEmpty(reason);
    var error = Assert.Throws<AssetException>(() => new Atlas([_face], [_sword], GetFont, _ => image));
    Assert.Contains($"'{_sword.Path}'", error.Message, StringComparison.Ordinal);
  }

  [Fact]
  public void WhatIsMissingSaysItsName() {
    var others = new Dictionary<string, ImageData>(StringComparer.Ordinal) { ["shield"] = Square(1, 0) };
    var error = Assert.Throws<AssetException>(() => new Atlas([_face], [_sword], GetFont, file => others[file.Path]));
    Assert.Contains($"'{_sword.Path}'", error.Message, StringComparison.Ordinal);
    Assert.IsType<KeyNotFoundException>(error.InnerException);
    Assert.Contains($"'{_sword.Path}'",
      Assert.Throws<AssetException>(() => new Atlas([_face], [_sword], GetFont, _ => null!)).Message,
      StringComparison.Ordinal);
    Assert.Contains($"'{_face.Path}'", Assert.Throws<AssetException>(() => CreateAtlas((_, _) => null!)).Message,
      StringComparison.Ordinal);
    var original = new AssetException("The pack is closed.");
    Assert.Same(original, Assert.Throws<AssetException>(() => CreateAtlas((_, _) => throw original)));
  }

  [Theory]
  [InlineData(0)]
  [InlineData(-4)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void ASizeThatCannotBeDrawnIsNotAskedFor(float size) {
    foreach (var getFont in new[] { GetFont, null }) {
      var atlas = new Atlas([new FontFace(FILE, 24), new FontFace(FILE, size)], [], getFont);
      Assert.Contains(FILE, Assert.Throws<AssetException>(() => atlas.Update(1080, 0)).Message,
        StringComparison.Ordinal);
    }

    Assert.Empty(_sizes);
  }

  [Theory]
  [InlineData("missing")]
  [InlineData("wrong")]
  [InlineData("too large")]
  public void AResizeThatFailsKeepsWhatWasThere(string problem) {
    HashSet<FontFace> broken = [];
    var atlas = new Atlas([new FontFace("first", 20), _face], [_sword], (face, size)
      => broken.Contains(face) switch {
        false => Load(size),
        true => problem switch {
          "missing" => throw new KeyNotFoundException(),
          "wrong" => Load(size) with { LineHeight = 0 },
          var _ => Enlarge(Load(size))
        }
      }, _ => Square(2, 9));
    atlas.Update(1080, 0);
    var (image, font, other, sword) = (atlas.Image, atlas.GetFont(_face), atlas.DefaultFont, atlas.GetImage(_sword));
    broken.Add(_face);
    Assert.False(atlas.Update(2160, 0));
    Assert.Throws<AssetException>(() => atlas.Update(2160, 1));
    Assert.Same(image, atlas.Image);
    Assert.Same(font, atlas.GetFont(_face));
    Assert.Same(other, atlas.DefaultFont);
    Assert.Equal((sword, 2, 1), (atlas.GetImage(_sword), atlas.Scale, atlas.DrawnScale));
    broken.Clear();
    Assert.True(atlas.Update(2160, 0));
    Assert.Equal((font.LineHeight * 2, 2), (atlas.GetFont(_face).LineHeight, atlas.DrawnScale));
  }

  [Fact]
  public void AnImageOfBeforeDoesNotChange() {
    var atlas = CreateAtlas(GetFont);
    var image = atlas.Image;
    byte[] pixels = [.. image.Pixels];
    Resize(atlas, 2160);
    Assert.NotSame(image, atlas.Image);
    Assert.Equal(pixels, image.Pixels);
  }

  private FontData GetFont(FontFace face, float size) {
    _sizes.Add(size);
    return Load(size);
  }

  private static FontData Load(float size)
    => FontLoader.Read(_font, FILE, size);

  /// <summary>Creates an atlas with a font of size 24 and an image of 10 × 20 pixels, and draws it.</summary>
  private static Atlas CreateAtlas(Func<FontFace, float, FontData> getFont, float reach = 0) {
    var atlas = new Atlas([_face with { Reach = reach }], [_sword], getFont,
      _ => new ImageData(10, 20, new byte[10 * 20 * 4]));
    atlas.Update(1080, 0);
    return atlas;
  }

  private static void Resize(Atlas atlas, float height) {
    atlas.Update(height, 0);
    Assert.True(atlas.Update(height, 1));
  }

  private static UiQuad[] Draw(Atlas atlas, Func<Element> compose, float height = 1080) {
    var (screen, canvas, size) = (new Screen(compose), new Canvas(atlas), new Vector2(1920, height));
    screen.Open(atlas);
    screen.Update(size);
    canvas.Begin(size);
    screen.Draw(canvas);
    return [.. canvas.Quads];
  }

  /// <summary>The image of a character has whole pixels, so its edges move by up to one of them at each side.</summary>
  private static float GetTolerance(float drawn)
    => 1 + 2 * MathF.Max(1, 24 / drawn);

  private static void AssertNear(IReadOnlyList<UiQuad> expected, IReadOnlyList<UiQuad> actual, float tolerance) {
    Assert.Equal(expected.Count, actual.Count);
    Assert.NotEmpty(expected);
    foreach (var (one, two) in expected.Zip(actual)) AssertNear(one.Area, two.Area, tolerance);
  }

  private static void AssertNear(RectangleF expected, RectangleF actual, float tolerance) {
    Assert.Equal(expected.Left, actual.Left, tolerance);
    Assert.Equal(expected.Top, actual.Top, tolerance);
    Assert.Equal(expected.Right, actual.Right, tolerance);
    Assert.Equal(expected.Bottom, actual.Bottom, tolerance);
  }

  private static ImageData Square(int size, byte value) {
    var pixels = new byte[size * size * 4];
    pixels.AsSpan().Fill(value);
    for (var index = 3; index < pixels.Length; index += 4) pixels[index] = 255;

    return new ImageData(size, size, pixels);
  }

  /// <summary>Returns the same font in an image that does not fit in the atlas.</summary>
  private static FontData Enlarge(FontData font) {
    var image = font.Image;
    var pixels = new byte[image.Width * 5000 * 4];
    image.Pixels.CopyTo(pixels, 0);
    return font with { Image = new ImageData(image.Width, 5000, pixels) };
  }

  /// <summary>Returns the pixels of a font with another value in one channel of the corner that should be white.</summary>
  private static byte[] Paint(ImageData image, byte value) {
    byte[] pixels = [.. image.Pixels];
    pixels[(2 * image.Width + 2) * 4 + 1] = value;
    return pixels;
  }

  private static byte[] GetPixel(ImageData image, float x, float y)
    => image.Pixels[(((int)(y * image.Height) * image.Width + (int)(x * image.Width)) * 4)..][..4];
}
