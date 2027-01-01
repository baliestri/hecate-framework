// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>Draws a pretended game, with light and dark parts that go by behind the interface.</summary>
public static class HudField {
  /// <summary>Radius of what the name follows, in pixels of the interface.</summary>
  public const float RADIUS = 44;

  private const float STEP = 190;
  private readonly static float[] _heights = [0.42f, 0.66f, 0.3f, 0.54f, 0.78f, 0.36f, 0.6f];

  /// <summary>Draws everything.</summary>
  /// <param name="canvas">Where to draw.</param>
  /// <param name="area">Part of the window where the game is, in pixels.</param>
  /// <param name="scale">Pixels of the window for each one of the interface.</param>
  /// <param name="seconds">Time since the game started.</param>
  /// <param name="target">Center of what the name follows.</param>
  public static void Draw(Canvas canvas, RectangleF area, float scale, float seconds, Vector2 target) {
    ArgumentNullException.ThrowIfNull(canvas);
    canvas.PushClip(area, 16 * scale);
    canvas.Fill(area, UiColor.FromRgb(0x6FA8C9), UiColor.FromRgb(0xF3E3C3), FillDirection.Down);
    DrawTowers(canvas, area, scale, seconds * 22, 0xDCE7E4, 0xA9C4C8, 0.8f);
    DrawTowers(canvas, area, scale, seconds * 60 + 90, 0x35586A, 0x17303D, 0.55f);
    var radius = RADIUS * scale;
    var disc = new RectangleF(target.X - radius, target.Y - radius, radius * 2, radius * 2);
    canvas.Shadow(disc, UiColor.FromRgb(0x10131C, 0.5f), 18 * scale, new Vector2(0, 10 * scale), radius: radius);
    canvas.Fill(disc, UiColor.FromRgb(0xFFD982), UiColor.FromRgb(0xD98E3A), FillDirection.Down, radius);
    canvas.PopClip();
  }

  private static void DrawTowers(Canvas canvas, RectangleF area, float scale, float distance, uint top, uint bottom,
    float tallest) {
    var (step, width) = (STEP * scale, STEP * 0.62f * scale);
    var first = (int)MathF.Floor(distance / STEP);
    for (var index = first; (index * STEP - distance) * scale < area.Width; index++) {
      var height = area.Height * tallest * _heights[index % _heights.Length];
      canvas.Fill(new RectangleF(area.X + index * step - distance * scale, area.Bottom - height, width, height),
        UiColor.FromRgb(top), UiColor.FromRgb(bottom), FillDirection.Down, new Corners(14 * scale, 14 * scale, 0, 0));
    }
  }
}
