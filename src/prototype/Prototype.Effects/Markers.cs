// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Graphics;

namespace Prototype.Effects;

/// <summary>Shows over the scene which effects are on: one square for each, filled or empty, under a line.</summary>
public static class Markers {
  private const float SIDE = 20;
  private const float SPACE = 10;
  private const float MARGIN = 24;

  private readonly static Vector4[] _colors = [
    new(0.55f, 0.6f, 0.68f, 1), new(1, 0.7f, 0.3f, 1), new(0.6f, 0.8f, 0.95f, 1), new(0.6f, 0.9f, 0.55f, 1),
    new(0.95f, 0.5f, 0.6f, 1)
  ];

  /// <summary>Opaque line that never changes, to see that no effect reaches the overlay.</summary>
  public static RectangleF Line => new(MARGIN, MARGIN, SIDE * _colors.Length + SPACE * (_colors.Length - 1), 6);

  /// <summary>Adds the line and the squares to a frame.</summary>
  /// <param name="frame">Frame to add to.</param>
  /// <param name="mix">Effects to show.</param>
  /// <param name="screen">Width and height of the screen, in pixels.</param>
  public static void Fill(RenderFrame frame, EffectMix mix, Vector2 screen) {
    ArgumentNullException.ThrowIfNull(frame);
    ArgumentNullException.ThrowIfNull(mix);
    Add(Line, new Vector4(0.5f, 0.75f, 0.65f, 1), 0, 0);
    foreach (var effect in Enum.GetValues<ImageEffect>()) {
      var left = MARGIN + (int)effect * (SIDE + SPACE);
      Add(new RectangleF(left, Line.Bottom + SPACE, SIDE, SIDE), _colors[(int)effect], 4, mix.IsOn(effect) ? 0 : 2);
    }

    void Add(RectangleF area, Vector4 color, float radius, float thickness) {
      frame.AddOverlay(new OverlayQuad(area, new RectangleF(0, 0, 1, 1), color,
        new RectangleF(0, 0, screen.X, screen.Y), radius, thickness));
    }
  }
}
