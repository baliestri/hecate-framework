// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Particles;

/// <summary>
///   The image that every effect shares, painted in code. It has four white pictures side by side, whose opacity gives the
///   shape. Sharing it is what lets the renderer draw different effects together.
/// </summary>
public static class Atlas {
  /// <summary>Pixels on each side of a picture.</summary>
  public const int SIDE = 128;

  private const int PICTURES = 4;

  /// <summary>A cloud with soft edges.</summary>
  public static RectangleF Puff => GetPart(0);

  /// <summary>A round light, strong in the center.</summary>
  public static RectangleF Glow => GetPart(1);

  /// <summary>A drop that gets thinner to the top.</summary>
  public static RectangleF Drop => GetPart(2);

  /// <summary>A sign made of lines.</summary>
  public static RectangleF Sign => GetPart(3);

  /// <summary>Paints the image, which is always the same.</summary>
  public static ImageData Create() {
    var pixels = new byte[SIDE * PICTURES * SIDE * 4];
    ReadOnlySpan<Func<Vector2, float>> pictures = [PaintPuff, PaintGlow, PaintDrop, PaintSign];
    for (var picture = 0; picture < PICTURES; picture++)
      for (var y = 0; y < SIDE; y++)
        for (var x = 0; x < SIDE; x++) {
          // From -1 to 1, with Y up.
          var point = new Vector2(x + 0.5f, SIDE - y - 0.5f) / (SIDE / 2f) - Vector2.One;
          var opacity = (byte)MathF.Round(Math.Clamp(pictures[picture](point), 0, 1) * 255);
          // White multiplied by the opacity, as in every image that is loaded.
          pixels.AsSpan((y * SIDE * PICTURES + picture * SIDE + x) * 4, 4).Fill(opacity);
        }

    return new ImageData(SIDE * PICTURES, SIDE, pixels);
  }

  private static RectangleF GetPart(int picture)
    => new((float)picture / PICTURES, 0, 1f / PICTURES, 1);

  private static float PaintPuff(Vector2 point) {
    // Two layers of waves that bend each other, so that it does not look like a plain ball.
    var bend = new Vector2(MathF.Sin(point.Y * 4 + 1), MathF.Sin(point.X * 5 + 2)) * 0.13f;
    var detail = MathF.Sin(point.X * 9 + point.Y * 4) * MathF.Sin(point.Y * 8 - point.X * 3) * 0.12f;
    var edge = Fade((point + bend).Length() + detail);
    return edge * Fade(point.Length()) * 1.4f;
  }

  private static float PaintGlow(Vector2 point) {
    var fade = Fade(point.Length());
    return fade * fade;
  }

  private static float PaintDrop(Vector2 point)
    => Fade(MathF.Abs(point.X)) * Fade(MathF.Abs(point.Y)) * (1 - point.Y) / 2 * 1.6f;

  private static float PaintSign(Vector2 point) {
    var distance = point.Length();
    var ring = MathF.Abs(distance - 0.8f);
    var square = MathF.Abs(MathF.Max(MathF.Abs(point.X), MathF.Abs(point.Y)) - 0.5f);
    var diamond = MathF.Abs(MathF.Abs(point.X) + MathF.Abs(point.Y) - 0.72f);
    var nearest = MathF.Min(ring, MathF.Min(square, diamond));
    return Math.Clamp((0.06f - nearest) * SIDE / 2, 0, 1);
  }

  /// <summary>Goes from 1 in the center to 0 at a distance of 1, without a visible end.</summary>
  private static float Fade(float distance) {
    var rest = Math.Clamp(1 - distance, 0, 1);
    return rest * rest * (3 - 2 * rest);
  }
}
