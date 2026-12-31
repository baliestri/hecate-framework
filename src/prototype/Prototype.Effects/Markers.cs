// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.UI;

namespace Prototype.Effects;

/// <summary>Shows over the scene which effects are on: one square for each, filled or empty, under a line.</summary>
public static class Markers {
  private const float SIDE = 20;
  private const float SPACE = 10;
  private const float MARGIN = 24;

  private readonly static Vector4[] _colors = [
    new(0.55f, 0.6f, 0.68f, 1), new(1, 0.7f, 0.3f, 1), new(0.6f, 0.8f, 0.95f, 1), new(0.6f, 0.9f, 0.55f, 1),
    new(0.95f, 0.5f, 0.6f, 1), new(0.95f, 0.92f, 0.7f, 1)
  ];

  /// <summary>Opaque line that never changes, to see that no effect reaches the overlay.</summary>
  public static RectangleF Line => new(MARGIN, MARGIN, SIDE * _colors.Length + SPACE * (_colors.Length - 1), 6);

  /// <summary>Draws the line and the squares.</summary>
  /// <param name="canvas">Canvas to draw on.</param>
  /// <param name="mix">Effects to show.</param>
  public static void Draw(Canvas canvas, EffectMix mix) {
    ArgumentNullException.ThrowIfNull(canvas);
    ArgumentNullException.ThrowIfNull(mix);
    canvas.Fill(Line, new Vector4(0.5f, 0.75f, 0.65f, 1));
    foreach (var effect in Enum.GetValues<ImageEffect>()) {
      var area = new RectangleF(MARGIN + (int)effect * (SIDE + SPACE), Line.Bottom + SPACE, SIDE, SIDE);
      if (mix.IsOn(effect)) { canvas.Fill(area, _colors[(int)effect], 4); }
      else { canvas.Outline(area, _colors[(int)effect], 2, 4); }
    }
  }
}
