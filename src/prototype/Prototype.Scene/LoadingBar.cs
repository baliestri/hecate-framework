// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Assets;
using Sylphie.Graphics;

namespace Prototype.Scene;

/// <summary>Shows how much of a scene is loaded.</summary>
public static class LoadingBar {
  private const float WIDTH = 0.3f; // Of the window.
  private const float HEIGHT = 10; // In pixels, as the others.
  private const float MARGIN = 3;

  private readonly static RectangleF _whole = new(0, 0, 1, 1);

  /// <summary>One white pixel, which the overlay needs to draw plain rectangles.</summary>
  public static ImageData Image => new(1, 1, [255, 255, 255, 255]);

  /// <summary>Draws the bar at the center of the window.</summary>
  /// <param name="frame">Frame that receives it.</param>
  /// <param name="size">Size of the window, in pixels.</param>
  /// <param name="progress">From 0 to 1.</param>
  public static void Draw(RenderFrame frame, Vector2 size, float progress) {
    ArgumentNullException.ThrowIfNull(frame);
    var width = MathF.Round(size.X * WIDTH);
    var bar = new RectangleF(MathF.Round((size.X - width) / 2), MathF.Round((size.Y - HEIGHT) / 2), width, HEIGHT);
    var back = RectangleF.Inflate(bar, MARGIN, MARGIN);
    frame.AddOverlay(new OverlayQuad(back, _whole, new Vector4(1, 1, 1, 0.15f), back, new Vector4(back.Height / 2)));
    // The clip area cuts the bar, so its corners stay round while it is short.
    var filled = bar with { Width = width * progress };
    frame.AddOverlay(new OverlayQuad(bar, _whole, new Vector4(1, 0.69f, 0.23f, 1), filled, new Vector4(HEIGHT / 2)));
  }
}
