// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Numerics;

namespace Hecate.UI;

/// <summary>Collects the rectangles of one frame, from back to front. Positions are in pixels from the top left.</summary>
public sealed class Canvas {
  private readonly Atlas? _atlas;
  private readonly Stack<(RectangleF Area, ClipShape? Shape)> _clips = [];
  private readonly List<UiQuad> _quads = [];
  private readonly Stack<float> _saturations = [];
  private readonly Stack<Sector?> _sectors = [];
  private readonly Stack<CanvasTransform> _transforms = [];
  private RectangleF _clip;
  private float _saturation = 1;
  private Sector? _sector;
  private ClipShape? _shape;
  private CanvasTransform _transform = CanvasTransform.None;

  /// <summary>Creates a canvas that draws with the image of a font.</summary>
  public Canvas(Font font) {
    ArgumentNullException.ThrowIfNull(font);
    Font = font;
  }

  /// <summary>Creates a canvas that draws with the image of an atlas.</summary>
  public Canvas(Atlas atlas) {
    ArgumentNullException.ThrowIfNull(atlas);
    _atlas = atlas;
  }

  /// <summary>Font of the text written without another one: the first one of the atlas, if there is an atlas.</summary>
  public Font Font => field ?? _atlas!.DefaultFont;

  /// <summary>Size of the screen, in pixels.</summary>
  [SuppressMessage("ReSharper", "UnusedAutoPropertyAccessor.Global",
    Justification = "Public for the game, which draws on the canvas.")]
  public Vector2 Size { get; private set; }

  /// <summary>Rectangles of this frame, from back to front.</summary>
  public IReadOnlyList<UiQuad> Quads => _quads;

  /// <summary>Discards the previous frame.</summary>
  public void Begin(Vector2 size) {
    Size = size;
    _quads.Clear();
    _clips.Clear();
    _sectors.Clear();
    _saturations.Clear();
    _transforms.Clear();
    _transform = CanvasTransform.None;
    _clip = new RectangleF(0, 0, size.X, size.Y);
    (_shape, _sector, _saturation) = (null, null, 1);
  }

  /// <summary>Hides what is drawn outside an area, until <see cref="PopClip" />. Areas inside others add up.</summary>
  public void PushClip(RectangleF area) {
    _clips.Push((_clip, _shape));
    _clip = RectangleF.Intersect(_clip, _transform.Apply(area));
  }

  /// <summary>
  ///   Hides what is drawn outside a shape with soft edges, until <see cref="PopClip" />. Inside another one, only the
  ///   last has its corners and its slant, and the other cuts as a rectangle.
  /// </summary>
  /// <param name="area">Place of the shape.</param>
  /// <param name="radius">Radius of the corners, in pixels.</param>
  /// <param name="slant">Angle of the sides, in radians. A positive one takes the top to the right.</param>
  public void PushClip(RectangleF area, Corners radius, float slant = 0) {
    var lean = MathF.Abs(MathF.Tan(ClipShape.VerifySlant(slant))) * area.Height / 2;
    PushClip(RectangleF.Inflate(area, lean, 0));
    if (radius == default &&
        slant.Equals(0)) { return; }

    area = _transform.Apply(area);
    _shape = new ClipShape(area, FitRadius(radius, area, _transform.Scale), slant);
  }

  /// <summary>Goes back to the area from before the last <see cref="PushClip(RectangleF)" />.</summary>
  public void PopClip()
    => (_clip, _shape) = _clips.Pop();

  /// <summary>
  ///   Hides what is drawn outside a part of a turn, until <see cref="PopSector" />. It starts at the top and goes
  ///   clockwise. Inside another one, only the last counts.
  /// </summary>
  /// <param name="center">Point around which it turns.</param>
  /// <param name="amount">From 0, nothing, to 1, the whole turn.</param>
  public void PushSector(Vector2 center, float amount) {
    if (amount is not (>= 0 and <= 1)) {
      throw new ArgumentOutOfRangeException(nameof(amount), amount, "A part of a turn goes from 0 to 1.");
    }

    _sectors.Push(_sector);
    _sector = amount < 1 ? new Sector(_transform.Apply(center), amount) : null;
  }

  /// <summary>Goes back to the part from before the last <see cref="PushSector" />.</summary>
  public void PopSector()
    => _sector = _sectors.Pop();

  /// <summary>Takes color from what is drawn, until <see cref="PopSaturation" />. One inside another adds to it.</summary>
  /// <param name="amount">How much is left, from 0, gray, to 1.</param>
  internal void PushSaturation(float amount) {
    _saturations.Push(_saturation);
    _saturation *= amount;
  }

  /// <summary>Goes back to the colors from before the last <see cref="PushSaturation" />.</summary>
  internal void PopSaturation()
    => _saturation = _saturations.Pop();

  /// <summary>
  ///   Changes the size, the place, and the opacity of what is drawn, until <see cref="PopTransform" />. One inside
  ///   another adds to it.
  /// </summary>
  /// <param name="origin">Point that stays where it is while the size changes.</param>
  /// <param name="scale">Size, where 1 is the normal one.</param>
  /// <param name="offset">Distance from the normal place, in pixels.</param>
  /// <param name="opacity">From 0, invisible, to 1.</param>
  public void PushTransform(Vector2 origin, float scale, Vector2 offset, float opacity = 1) {
    ArgumentOutOfRangeException.ThrowIfNegative(scale);
    _transforms.Push(_transform);
    _transform = new CanvasTransform(_transform.Scale * scale,
      _transform.Offset + _transform.Scale * (origin * (1 - scale) + offset), _transform.Opacity * opacity);
  }

  /// <summary>Goes back to how it was before the last <see cref="PushTransform" />.</summary>
  public void PopTransform()
    => _transform = _transforms.Pop();

  /// <summary>Draws a plain rectangle.</summary>
  /// <param name="area">Place on the screen.</param>
  /// <param name="color">Color and opacity.</param>
  /// <param name="radius">Radius of the corners, in pixels.</param>
  /// <param name="slant">Angle of the sides, in radians. A positive one takes the top to the right.</param>
  public void Fill(RectangleF area, Vector4 color, Corners radius = default, float slant = 0)
    => Add(new UiQuad(area, GetPlainSource(), color, default, radius) { Slant = ClipShape.VerifySlant(slant) });

  /// <summary>Draws a rectangle whose color changes from one side to the other.</summary>
  /// <param name="area">Place on the screen.</param>
  /// <param name="from">Color and opacity where it starts.</param>
  /// <param name="to">Color and opacity where it ends.</param>
  /// <param name="direction">Where it goes to.</param>
  /// <param name="radius">Radius of the corners, in pixels.</param>
  /// <param name="slant">Angle of the sides, in radians. A positive one takes the top to the right.</param>
  public void Fill(RectangleF area, Vector4 from, Vector4 to, FillDirection direction, Corners radius = default,
    float slant = 0)
    => Add(new UiQuad(area, GetPlainSource(), from, default, radius) {
      EndColor = to, Direction = UI.Fill.VerifyDirection(direction), Slant = ClipShape.VerifySlant(slant)
    });

  /// <summary>Draws the shadow of a rectangle, or a glow around it.</summary>
  /// <param name="area">Rectangle that has the shadow.</param>
  /// <param name="color">Color and opacity.</param>
  /// <param name="blur">Distance from the edges at which it disappears, in pixels, or 0 for a sharp one.</param>
  /// <param name="offset">Distance from the rectangle, in pixels.</param>
  /// <param name="spread">How much larger than the rectangle it is at each side, in pixels.</param>
  /// <param name="radius">Radius of the corners of the rectangle, in pixels.</param>
  /// <param name="isOutside">Whether it only appears outside the rectangle, which may be translucent.</param>
  /// <param name="slant">Angle of the sides, in radians. A positive one takes the top to the right.</param>
  public void Shadow(RectangleF area, Vector4 color, float blur, Vector2 offset = default, float spread = 0,
    Corners radius = default, bool isOutside = true, float slant = 0)
    => Add(new UiQuad(area, GetPlainSource(), color, default, radius) {
      Blur = UI.Shadow.VerifyBlur(blur), Offset = UI.Shadow.VerifyOffset(offset),
      Spread = UI.Shadow.VerifySpread(spread), IsOutside = isOutside,
      Slant = ClipShape.VerifySlant(slant)
    });

  /// <summary>Draws only the outline of a rectangle, inside its edges.</summary>
  /// <param name="area">Rectangle around which the outline goes.</param>
  /// <param name="color">Color and opacity.</param>
  /// <param name="thickness">Thickness, in pixels. Without one, nothing is drawn.</param>
  /// <param name="radius">Radius of the corners outside, in pixels.</param>
  /// <param name="slant">Angle of the sides, in radians. A positive one takes the top to the right.</param>
  public void Outline(RectangleF area, Vector4 color, float thickness, Corners radius = default, float slant = 0) {
    slant = ClipShape.VerifySlant(slant);
    if (thickness > 0) {
      Add(new UiQuad(area, GetPlainSource(), color, default, radius, thickness) { Slant = slant });
    }
  }

  /// <summary>Draws a picture stretched over an area, with rounded corners when the radius is not zero.</summary>
  public void Paint(UiImage image, RectangleF area, Vector4 color, Corners radius = default)
    => AddImage(area, image.Source, color, radius);

  /// <summary>Draws a picture whose corners keep their size, while the sides and the middle stretch.</summary>
  /// <param name="image">Picture to draw.</param>
  /// <param name="area">Place on the screen.</param>
  /// <param name="color">Color and opacity that multiply the ones of the picture.</param>
  /// <param name="border">Size of the corners in the picture, in pixels.</param>
  /// <param name="scale">Size of a pixel of the corners on the screen.</param>
  public void Paint(UiImage image, RectangleF area, Vector4 color, float border, float scale = 1) {
    ArgumentOutOfRangeException.ThrowIfNegative(border);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(scale);
    // Areas too small for the corners shrink them.
    var size = MathF.Min(MathF.Round(border * scale), MathF.Min(area.Width, area.Height) / 2);
    var cut = new Vector2(border) / image.Size * new Vector2(image.Source.Width, image.Source.Height);
    // Two pieces that meet inside a pixel would each cover only a part of it, which shows as a line.
    ReadOnlySpan<float> x = [area.Left, MathF.Round(area.Left + size), MathF.Round(area.Right - size), area.Right];
    ReadOnlySpan<float> y = [area.Top, MathF.Round(area.Top + size), MathF.Round(area.Bottom - size), area.Bottom];
    ReadOnlySpan<float> u = [
      image.Source.Left, image.Source.Left + cut.X, image.Source.Right - cut.X, image.Source.Right
    ];
    ReadOnlySpan<float> v = [
      image.Source.Top, image.Source.Top + cut.Y, image.Source.Bottom - cut.Y, image.Source.Bottom
    ];
    for (var row = 0; row < 3; row++)
      for (var column = 0; column < 3; column++)
        AddImage(RectangleF.FromLTRB(x[column], y[row], x[column + 1], y[row + 1]),
          RectangleF.FromLTRB(u[column], v[row], u[column + 1], v[row + 1]), color, 0);
  }

  /// <summary>Writes one line, whose top left is the given position.</summary>
  public void Write(ReadOnlySpan<char> text, Vector2 position, Vector4 color)
    => Write(Font, text, position, color);

  /// <summary>Writes one line with another font, whose top left is the given position.</summary>
  /// <param name="font">Font from the same image as the one of the canvas.</param>
  /// <param name="text">Text without line breaks.</param>
  /// <param name="position">Top left of the line, in pixels.</param>
  /// <param name="color">Color and opacity.</param>
  /// <param name="scale">Stretches the characters. Only 1 is as sharp as they were drawn.</param>
  public void Write(Font font, ReadOnlySpan<char> text, Vector2 position, Vector4 color, float scale = 1) {
    ArgumentNullException.ThrowIfNull(font);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(scale);
    var pen = position.X;
    var baseline = MathF.Round(position.Y + font.Ascent * scale);
    var pixel = font.Ratio * scale;
    foreach (var character in text.EnumerateRunes()) {
      var glyph = font.GetGlyph(character);
      var source = glyph.Source;
      // Whole pixels keep the characters as sharp as they were drawn.
      if (source.Width > 0) {
        Add(new UiQuad(new RectangleF(MathF.Round(pen) + glyph.Offset.X * scale, baseline + glyph.Offset.Y * scale,
          source.Width * pixel, source.Height * pixel), font.GetSource(source), color, default, 0));
      }

      pen += glyph.Advance * scale;
    }
  }

  /// <summary>Draws what surrounds the characters of a line: an outline, or a soft shadow.</summary>
  /// <param name="font">Font with a reach.</param>
  /// <param name="text">Text without line breaks.</param>
  /// <param name="position">Top left of the line, in pixels.</param>
  /// <param name="color">Color and opacity.</param>
  /// <param name="scale">Stretches the characters.</param>
  /// <param name="spread">How far from the characters it is solid, in pixels.</param>
  /// <param name="blur">Distance from there until it disappears, in pixels, or 0 for a sharp one.</param>
  /// <param name="offset">Distance from the characters, in pixels.</param>
  internal void WriteAround(Font font, ReadOnlySpan<char> text, Vector2 position, Vector4 color, float scale,
    float spread, float blur, Vector2 offset = default) {
    var pen = position.X;
    var baseline = MathF.Round(position.Y + font.Ascent * scale);
    var pixel = font.Ratio * scale;
    foreach (var character in text.EnumerateRunes()) {
      var glyph = font.GetGlyph(character);
      if (glyph.Source is { Width: > 0, Height: > 0 } source) {
        var margin = font.Margin * font.Ratio;
        // The characters are in whole pixels, and only the offset may not be.
        Add(new UiQuad(new RectangleF(MathF.Round(pen) + (glyph.Offset.X - margin) * scale + offset.X,
          baseline + (glyph.Offset.Y - margin) * scale + offset.Y, (source.Width + font.Margin * 2) * pixel,
          (source.Height + font.Margin * 2) * pixel), font.GetDistances(character), color, default, default) {
          Spread = spread, Blur = blur, Range = font.Range * pixel
        });
      }

      pen += glyph.Advance * scale;
    }
  }

  /// <summary>Returns a white part of the image.</summary>
  private RectangleF GetPlainSource()
    => Font.GetSource(new RectangleF(1.5f, 1.5f, 0, 0));

  private static Corners FitRadius(Corners radius, RectangleF area, float scale = 1)
    => radius.Scale(scale).Limit(MathF.Min(area.Width, area.Height) / 2);

  /// <summary>Adds a part of an image, whose colors are only known when it is drawn.</summary>
  private void AddImage(RectangleF area, RectangleF source, Vector4 color, Corners radius = default)
    => Add(new UiQuad(area, source, color, default, radius), true);

  /// <summary>Applies the transform and the clip to a rectangle, and keeps it if some of it appears.</summary>
  private void Add(in UiQuad quad, bool hasImage = false) {
    var (area, scale, opacity) = (_transform.Apply(quad.Area), _transform.Scale, _transform.Opacity);
    var (offset, blur, spread) = (quad.Offset * scale, quad.Blur * scale, quad.Spread * scale);
    // The image of the distances to a character already has the space around it.
    var (growth, reach) = quad.Range > 0 ? (0, 0) : (spread, blur + spread);
    if (opacity <= 0 ||
        _sector is { Amount: 0 } ||
        area.Width <= 0 ||
        area.Height <= 0 ||
        MathF.Min(area.Width, area.Height) + growth * 2 <= 0) { return; }

    // The sides also pass the area by what they lean, and by what the distance from them takes along the rows.
    var lean = MathF.Abs(MathF.Tan(quad.Slant));
    var side = reach * MathF.Sqrt(1 + lean * lean) + lean * (area.Height / 2 + reach);
    if (!_clip.IntersectsWith(new RectangleF(area.X + offset.X - side, area.Y + offset.Y - reach,
          area.Width + side * 2, area.Height + reach * 2))) { return; }

    var saturation = hasImage ? 1 : _saturation;

    _quads.Add(quad with {
      Area = area, Clip = _clip, Color = UiColor.Fade(quad.Color, opacity, saturation),
      EndColor = UiColor.Fade(quad.EndColor, opacity, saturation), Radius = FitRadius(quad.Radius, area, scale),
      Thickness = quad.Thickness * scale, Offset = offset, Blur = blur, Spread = spread, Range = quad.Range * scale,
      ClipShape = _shape, Sector = _sector, Saturation = hasImage ? _saturation : 1
    });
  }
}
