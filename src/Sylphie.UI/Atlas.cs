// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Numerics;
using Sylphie.Assets;

namespace Sylphie.UI;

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

  private readonly Dictionary<FontFace, Font> _fonts = [];
  private readonly Dictionary<ImageFile, UiImage[]> _images = [];
  private readonly Dictionary<ImageFile, ImageData[]> _pictures = [];
  private ImageData? _image;
  private float _wait;

  /// <param name="fonts">Every font used. Text without a font uses the first one.</param>
  /// <param name="images">Every image used.</param>
  /// <exception cref="AssetException">An image cannot be loaded.</exception>
  public Atlas(IEnumerable<FontFace> fonts, IEnumerable<ImageFile> images) {
    ArgumentNullException.ThrowIfNull(fonts);
    ArgumentNullException.ThrowIfNull(images);
    _faces = [.. fonts.Distinct()];
    if (_faces.Length == 0) { throw new ArgumentException("At least one font is needed.", nameof(fonts)); }

    foreach (var image in images.Distinct())
      _pictures.Add(image, ImageReducer.Reduce(ImageLoader.Load(GetPath(image.Path))));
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
  /// <exception cref="AssetException">A font cannot be loaded, or not everything fits.</exception>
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
    var fonts = _faces.ToDictionary(face => face, face => FontLoader.Load(GetPath(face.Path), face.Size * Scale));
    var distances = fonts.Where(font => font.Key.Reach > 0).ToDictionary(font => font.Key,
      font => new GlyphDistances(font.Value, font.Key.Reach * Scale));
    var parts = fonts.Select(font => (font.Key.Path, font.Value.Image))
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

    foreach (var (font, place) in fonts.Zip(places))
      _fonts[font.Key] = new Font(font.Value, font.Key, place, new Size(size, size));

    // The places are in the order of the parts.
    var next = new Queue<Point>(places.Skip(fonts.Count));
    foreach (var (file, versions) in _pictures)
      _images[file] = [.. versions.Select(image => Locate(image, next.Dequeue(), size))];

    foreach (var ((face, font), place) in fonts.Zip(places)) {
      if (!distances.TryGetValue(face, out var around)) { continue; }

      var found = around.Characters.ToDictionary(character => character, _ => next.Dequeue());
      _fonts[face] = new Font(font, face, place, new Size(size, size), found, around.Margin, around.Range);
    }

    _image = new ImageData(size, size, pixels);
    DrawnScale = Scale;
  }

  private static UiImage Locate(ImageData image, Point place, float size)
    => new(new RectangleF(place.X / size, place.Y / size, image.Width / size, image.Height / size),
      new Vector2(image.Width, image.Height));

  private static string GetPath(string path)
    => Path.Combine(AppContext.BaseDirectory, path);
}
