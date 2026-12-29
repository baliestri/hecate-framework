// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;
using Sylphie.Assets;

namespace Prototype.Particles;

/// <summary>
///   The image that every effect shares, painted in code. It has eight pictures in two rows, in shades of gray that the
///   color of each effect tints. Sharing it is what lets the renderer draw different effects together.
/// </summary>
public static class Atlas {
  /// <summary>Pixels on each side of a picture.</summary>
  public const int SIDE = 256;

  /// <summary>Transparent pixels around each picture.</summary>
  public const int MARGIN = 4;

  private const int COLUMNS = 4;
  private const int ROWS = 2;

  /// <summary>A flame with three points, made of flat faces.</summary>
  public static RectangleF WideFlame => GetPart(0);

  /// <summary>A flame with one point.</summary>
  public static RectangleF ThinFlame => GetPart(1);

  /// <summary>Smoke that is still together.</summary>
  public static RectangleF DenseSmoke => GetPart(2);

  /// <summary>Smoke that comes apart, with holes and threads.</summary>
  public static RectangleF ThinSmoke => GetPart(3);

  /// <summary>A round light, strong in the center.</summary>
  public static RectangleF Glow => GetPart(4);

  /// <summary>A drop that is thin at both ends.</summary>
  public static RectangleF Drop => GetPart(5);

  /// <summary>A sign made of lines.</summary>
  public static RectangleF Sign => GetPart(6);

  /// <summary>A ray that starts at the bottom and vanishes at the top.</summary>
  public static RectangleF Beam => GetPart(7);

  /// <summary>Paints the image, which is always the same.</summary>
  public static ImageData Create() {
    const float SCALE = SIDE / 2f - MARGIN;
    var pixels = new byte[SIDE * COLUMNS * SIDE * ROWS * 4];
    ReadOnlySpan<Func<Vector2, Shade>> pictures = [
      PaintWideFlame, PaintThinFlame, point => PaintSmoke(point, 3, 0.36f), point => PaintSmoke(point, 11, 0.5f),
      PaintGlow, PaintDrop, PaintSign, PaintBeam
    ];
    for (var picture = 0; picture < pictures.Length; picture++)
      for (var y = MARGIN; y < SIDE - MARGIN; y++)
        for (var x = MARGIN; x < SIDE - MARGIN; x++) {
          // From -1 to 1 inside the margin, with Y up.
          var point = new Vector2(x + 0.5f - SIDE / 2f, SIDE / 2f - y - 0.5f) / SCALE;
          var (light, opacity) = pictures[picture](point);
          opacity = Math.Clamp(opacity, 0, 1);
          var row = picture / COLUMNS * SIDE + y;
          var pixel = pixels.AsSpan((row * COLUMNS * SIDE + picture % COLUMNS * SIDE + x) * 4, 4);
          // The colors are multiplied by the opacity, as in every image that is loaded.
          pixel.Fill((byte)MathF.Round(Math.Clamp(light, 0, 1) * opacity * 255));
          pixel[3] = (byte)MathF.Round(opacity * 255);
        }

    return new ImageData(SIDE * COLUMNS, SIDE * ROWS, pixels);
  }

  private static RectangleF GetPart(int picture) {
    var (row, column) = Math.DivRem(picture, COLUMNS);
    return new RectangleF(column / (float)COLUMNS, row / (float)ROWS, 1f / COLUMNS, 1f / ROWS);
  }

  private static Shade PaintWideFlame(Vector2 point) {
    var inside = MathF.Max(GetTongue(point, new Vector2(0.05f, -0.98f), 1.94f, 0.4f, -0.16f),
      MathF.Max(GetTongue(point, new Vector2(-0.3f, -0.95f), 1.35f, 0.32f, -0.2f),
        GetTongue(point, new Vector2(0.36f, -0.95f), 1.1f, 0.3f, 0.18f)));
    return PaintFlame(point, inside);
  }

  private static Shade PaintThinFlame(Vector2 point)
    => PaintFlame(point, GetTongue(point, new Vector2(0, -0.98f), 1.94f, 0.52f, 0.22f));

  /// <summary>Fills what is inside of a flame, with a hard edge and faces of different shades.</summary>
  private static Shade PaintFlame(Vector2 point, float inside) {
    const float EDGE = 0.035f;
    var face = GetFace(point * 2.6f + new Vector2(0.3f, 0.1f));
    // The bottom is the hottest part.
    var heat = 1 - 0.3f * Math.Clamp((point.Y + 0.6f) / 1.6f, 0, 1);
    return new Shade(heat * (0.78f + 0.22f * face), Smooth(inside / EDGE));
  }

  /// <summary>Returns how far inside of a tongue of fire a point is, or a negative number outside.</summary>
  private static float GetTongue(Vector2 point, Vector2 origin, float height, float width, float bend) {
    var level = (point.Y - origin.Y) / height;
    if (level is <= 0 or >= 1) { return -1; }

    // Round at the bottom, widest at a third of the height, and with a sharp point that leans to one side.
    var half = width * 1.7f * MathF.Sqrt(level) * MathF.Pow(1 - level, 1.15f);
    var center = origin.X + bend * MathF.Sin(level * 4.2f) * level;
    return half - MathF.Abs(point.X - center);
  }

  /// <summary>Returns a shade from 0 to 1 for the triangle that has the point.</summary>
  private static float GetFace(Vector2 point) {
    var skewed = point with { X = point.X - point.Y * 0.5f };
    var cell = new Vector2(MathF.Floor(skewed.X), MathF.Floor(skewed.Y));
    var rest = skewed - cell;
    return Hash((int)cell.X * 2 + (rest.X + rest.Y > 1 ? 1 : 0), (int)cell.Y, 5);
  }

  private static Shade PaintSmoke(Vector2 point, int seed, float hole) {
    // The noise bends itself, which turns round spots into threads.
    var place = point * 1.15f + new Vector2(seed * 3.1f, seed * 1.7f);
    var bend = new Vector2(GetNoise(place, seed), GetNoise(place + new Vector2(5.2f, 1.3f), seed)) - new Vector2(0.5f);
    var density = GetNoise(place * 1.2f + bend * 4, seed + 1);
    // The edge follows the noise too, and never reaches the end of the picture.
    var ragged = GetNoise(place * 2 + bend * 2, seed + 2) - 0.5f;
    var edge = Smooth((0.62f - point.Length() + ragged * 1.5f) / 0.3f) * Smooth((1 - point.Length()) / 0.3f);
    return new Shade(0.62f + 0.6f * (density - 0.3f), Smooth((density - hole + 0.14f) / 0.3f) * edge);
  }

  private static Shade PaintGlow(Vector2 point) {
    var fade = Fade(point.Length());
    return new Shade(1, fade * fade);
  }

  private static Shade PaintDrop(Vector2 point) {
    // From 0 at the bottom to 1 at the top, which is the tail.
    var level = (point.Y + 1) / 2;
    var half = MathF.Sqrt(MathF.Max(level, 0)) * MathF.Pow(1 - level, 0.8f) * 1.7f;
    return new Shade(1, half <= 0.01f ? 0 : Fade(MathF.Abs(point.X) / half) * (1 - level * 0.6f));
  }

  private static Shade PaintSign(Vector2 point) {
    var distance = point.Length();
    var ring = MathF.Abs(distance - 0.85f);
    var square = MathF.Abs(MathF.Max(MathF.Abs(point.X), MathF.Abs(point.Y)) - 0.53f);
    var diamond = MathF.Abs(MathF.Abs(point.X) + MathF.Abs(point.Y) - 0.76f);
    var nearest = MathF.Min(ring, MathF.Min(square, diamond));
    return new Shade(1, (0.05f - nearest) * SIDE / 3);
  }

  private static Shade PaintBeam(Vector2 point) {
    var side = Fade(MathF.Abs(point.X));
    var level = (point.Y + 1) / 2;
    return new Shade(1, side * Smooth(level / 0.06f) * MathF.Pow(MathF.Max(1 - level, 0), 1.4f));
  }

  /// <summary>Returns smooth noise around 0.5, with details of four sizes.</summary>
  private static float GetNoise(Vector2 point, int seed) {
    var (sum, strength) = (0f, 0.5f);
    for (var layer = 0; layer < 4; layer++) {
      var cell = new Vector2(MathF.Floor(point.X), MathF.Floor(point.Y));
      var rest = point - cell;
      var amount = new Vector2(Smooth(rest.X), Smooth(rest.Y));
      var (x, y) = ((int)cell.X, (int)cell.Y);
      sum += strength * float.Lerp(float.Lerp(Hash(x, y, seed), Hash(x + 1, y, seed), amount.X),
        float.Lerp(Hash(x, y + 1, seed), Hash(x + 1, y + 1, seed), amount.X), amount.Y);
      point = point * 2.03f + new Vector2(17.3f, 9.1f);
      strength /= 2;
    }

    return sum / 0.9375f;
  }

  /// <summary>Returns a number from 0 to 1 that looks random, and is always the same for the same place.</summary>
  private static float Hash(int x, int y, int seed) {
    var value = (uint)x * 0x9E3779B1 ^ (uint)y * 0x85EBCA77 ^ (uint)seed * 0xC2B2AE3D;
    value = (value ^ value >> 15) * 0x2C1B3C6D;
    value = (value ^ value >> 12) * 0x297A2D39;
    return (value ^ value >> 15) / (float)uint.MaxValue;
  }

  /// <summary>Goes from 1 in the center to 0 at a distance of 1, without a visible end.</summary>
  private static float Fade(float distance)
    => Smooth(1 - distance);

  private static float Smooth(float value) {
    value = Math.Clamp(value, 0, 1);
    return value * value * (3 - 2 * value);
  }

  /// <summary>How bright and how opaque a point is.</summary>
  [StructLayout(LayoutKind.Auto)]
  private readonly record struct Shade(float Light, float Opacity);
}
