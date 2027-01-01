// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.UI;

namespace Prototype.Liquids;

/// <summary>The values of the water, at the bottom left of the window.</summary>
public static class WaterPanel {
  private const float MARGIN = 24; // In pixels, as the others.
  private const float PADDING = 14;
  private const float RADIUS = 10;
  private const float WIDTH = 230;

  private readonly static Vector4 _background = new(0.1f, 0.12f, 0.17f, 1);
  private readonly static Vector4 _text = new(0.95f, 0.96f, 0.97f, 1);

  /// <summary>Draws the lines.</summary>
  public static void Draw(Canvas canvas, IReadOnlyList<string> lines) {
    ArgumentNullException.ThrowIfNull(canvas);
    ArgumentNullException.ThrowIfNull(lines);
    var height = lines.Count * canvas.Font.LineHeight + PADDING * 2;
    var corner = new Vector2(MARGIN, canvas.Size.Y - MARGIN - height);
    canvas.Fill(new RectangleF(corner.X, corner.Y, WIDTH, height), _background, RADIUS);
    for (var index = 0; index < lines.Count; index++)
      canvas.Write(lines[index], corner + new Vector2(PADDING, PADDING + index * canvas.Font.LineHeight), _text);
  }
}
