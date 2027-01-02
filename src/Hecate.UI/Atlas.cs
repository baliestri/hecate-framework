// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Numerics;
using Hecate.Assets;

namespace Hecate.UI;

/// <summary>Puts every font and image of the interface in a single image, which one drawing call can use.</summary>
/// <remarks>Fonts are drawn for the height of the window, so they are sharp in any size.</remarks>
public sealed class Atlas {
  /// <summary>Seconds without a change of height before the fonts are drawn again.</summary>
  private const float DELAY = 0.25f;

  private const float REFERENCE_HEIGHT = 1080;
  private const float MINIMUM_SCALE = 0.5f;
  private const int SIZE = 2048;
  private const int MAXIMUM_SIZE = 4096;
  private readonly FontFace[] _faces;
  private readonly Dictionary<ImageFile, ImageData[]> _pictures = [];
  private readonly AtlasSources _sources;
  private Dictionary<FontFace, Font> _fonts = [];
  private ImageData? _image;
  private Dictionary<ImageFile, UiImage[]> _images = [];
  private float _wait;

  /// <param name="fonts">Every font used. Text without a font uses the first one.</param>
  /// <param name="images">Every image used.</param>
  /// <param name="getFont">
  ///   Returns the characters of a font for a size of a line, in pixels, which changes with the height of the window.
  ///   The ones of another size are stretched. Null draws the file at the path of the font, beside the program.
  /// </param>
  /// <param name="getImage">Returns the content of an image. Null reads the file at its path, beside the program.</param>
  /// <remarks>
  ///   This constructor asks for each image once, and <see cref="Update" /> asks for each font every time that it draws
  ///   them. Both wait for the answer, so what takes long is loaded before. The atlas keeps what it receives, which must
  ///   not change, and never releases it.
  /// </remarks>
  /// <exception cref="AssetException">An image cannot be loaded, or cannot be used.</exception>
  public Atlas(IEnumerable<FontFace> fonts, IEnumerable<ImageFile> images,
    Func<FontFace, float, FontData>? getFont = null, Func<ImageFile, ImageData>? getImage = null) {
    ArgumentNullException.ThrowIfNull(fonts);
    ArgumentNullException.ThrowIfNull(images);
    _faces = [.. fonts.Distinct()];
    if (_faces.Length == 0) { throw new ArgumentException("At least one font is needed.", nameof(fonts)); }

    _sources = new AtlasSources(getFont, getImage);
    foreach (var image in images.Distinct()) _pictures.Add(image, ImageReducer.Reduce(_sources.GetImage(image)));
  }

  /// <summary>Image to give to the renderer each time that <see cref="Update" /> returns true.</summary>
  public ImageData Image {
    get
    {
      VerifyDrawn();
      return _image;
    }
  }

  /// <summary>How many pixels of the window there are in one of the interface.</summary>
  public float Scale { get; private set; }

  /// <summary>Scale for which the fonts were drawn, which is behind while the window is being resized.</summary>
  internal float DrawnScale { get; private set; }

  internal FontFace DefaultFace => _faces[0];

  internal Font DefaultFont => GetFont(DefaultFace);

  /// <summary>Follows the height of the window. Returns true when <see cref="Image" /> changed.</summary>
  /// <param name="height">Height of the window, in pixels.</param>
  /// <param name="seconds">Time since the previous call.</param>
  /// <remarks>After an exception, what was drawn before is still there, and the next call tries again.</remarks>
  /// <exception cref="AssetException">A font cannot be loaded or used, or not everything fits.</exception>
  public bool Update(float height, float seconds) {
    var scale = MathF.Max(height / REFERENCE_HEIGHT, MINIMUM_SCALE);
    _wait = scale.Equals(Scale) ? _wait + seconds : 0;
    Scale = scale;
    if (_image is not null &&
        (scale.Equals(DrawnScale) || _wait < DELAY)) { return false; }

    Draw();
    return true;
  }

  internal Font GetFont(FontFace face) {
    VerifyDrawn();
    return _fonts.TryGetValue(face, out var font)
      ? font
      : throw new InvalidOperationException($"The font '{face.Path}' of size {face.Size} was not given to the atlas.");
  }

  /// <summary>Checks that an image was given, even if the atlas was not drawn yet.</summary>
  internal void Verify(ImageFile image) {
    if (!_pictures.ContainsKey(image)) { throw CreateMissing(image); }
  }

  internal UiImage GetImage(ImageFile image)
    => GetVersions(image)[0];

  /// <summary>Returns the version of an image to draw with a height, in pixels: the smallest that is not smaller.</summary>
  internal UiImage GetImage(ImageFile image, float height) {
    var versions = GetVersions(image);
    var index = versions.Length - 1;
    while (index > 0 &&
           versions[index].Size.Y < height) index--;

    return versions[index];
  }

  private UiImage[] GetVersions(ImageFile image) {
    VerifyDrawn();
    return _images.TryGetValue(image, out var versions) ? versions : throw CreateMissing(image);
  }

  private static InvalidOperationException CreateMissing(ImageFile image)
    => new($"The image '{image.Path}' was not given to the atlas.");

  [MemberNotNull(nameof(_image))]
  private void VerifyDrawn() {
    if (_image is null) { throw new InvalidOperationException("Call Update before using the atlas."); }
  }

  private void Draw() {
    var fonts = _faces.Zip(_sources.GetFonts(_faces, Scale)).ToArray();
    var distances = fonts.Where(font => font.First.Reach > 0).ToDictionary(font => font.First, MeasureDistances);
    var parts = fonts.Select(font => (font.First.Path, font.Second.Image))
      .Concat(_pictures.SelectMany(picture => picture.Value.Select(image => (picture.Key.Path, Image: image))))
      .Concat(distances.SelectMany(font => font.Value.Images.Select(image => (font.Key.Path, Image: image))))
      .ToArray();
    var size = SIZE;
    var places = AtlasPacker.Pack(parts, size, out var missing);
    if (missing is not null) { places = AtlasPacker.Pack(parts, size = MAXIMUM_SIZE, out missing); }

    if (missing is not null) {
      throw new AssetException($"The fonts and images do not fit in {size} × {size} pixels, starting at '{missing}'.");
    }

    var pixels = new byte[size * size * 4];
    foreach (var (part, place) in parts.Zip(places)) AtlasPacker.Copy(part.Image, pixels, size, place);

    // The places are in the order of the parts.
    var next = new Queue<Point>(places.Skip(fonts.Length));
    var images = _pictures.ToDictionary(picture => picture.Key,
      picture => picture.Value.Select(image => Locate(image, next.Dequeue(), size)).ToArray());
    var drawn = new Dictionary<FontFace, Font>();
    foreach (var ((face, font), place) in fonts.Zip(places)) {
      var ratio = GetRatio(face, font);
      if (!distances.TryGetValue(face, out var around)) {
        drawn.Add(face, new Font(font, face, ratio, place, new Size(size, size)));
        continue;
      }

      var found = around.Characters.ToDictionary(character => character, _ => next.Dequeue());
      drawn.Add(face, new Font(font, face, ratio, place, new Size(size, size), found, around.Margin, around.Range));
    }

    // Only now, when nothing else can fail, what was drawn before is replaced.
    (_fonts, _images, _image, DrawnScale) = (drawn, images, new ImageData(size, size, pixels), Scale);
  }

  private GlyphDistances MeasureDistances((FontFace Face, FontData Data) font) {
    var (reach, ratio) = (font.Face.Reach * Scale, GetRatio(font.Face, font.Data));
    return reach / ratio < MAXIMUM_SIZE
      ? new GlyphDistances(font.Data, reach, 1 / ratio)
      : throw new AssetException($"The reach of the font '{font.Face.Path}' does not fit in {MAXIMUM_SIZE} pixels.");
  }

  /// <summary>Returns how many pixels of the window there are in one of the image of a font.</summary>
  private float GetRatio(FontFace face, FontData font)
    => face.Size * Scale / font.Size;

  private static UiImage Locate(ImageData image, Point place, float size)
    => new(new RectangleF(place.X / size, place.Y / size, image.Width / size, image.Height / size),
      new Vector2(image.Width, image.Height));
}
