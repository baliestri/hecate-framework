// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.UI;

namespace Prototype.Effects;

/// <summary>Lines of text at the bottom left, as sharp as the window, whatever the resolution of the scene.</summary>
public static class TextPanel {
  private const float MARGIN = 24; // In pixels, as the others.
  private const float PADDING = 14;
  private const float RADIUS = 10;

  private readonly static Vector4 _background = new(0.1f, 0.12f, 0.17f, 1);
  private readonly static Vector4 _text = new(0.95f, 0.96f, 0.97f, 1);

  /// <summary>Draws the lines, or nothing when there are none.</summary>
  public static void Draw(Canvas canvas, IReadOnlyList<string> lines) {
    ArgumentNullException.ThrowIfNull(canvas);
    ArgumentNullException.ThrowIfNull(lines);
    if (lines.Count == 0) { return; }

    var font = canvas.Font;
    var size = new Vector2(lines.Max(line => font.Measure(line)), lines.Count * font.LineHeight) +
               new Vector2(PADDING * 2);
    var corner = new Vector2(MARGIN, canvas.Size.Y - MARGIN - size.Y);
    canvas.Fill(new RectangleF(corner.X, corner.Y, size.X, size.Y), _background, RADIUS);
    for (var index = 0; index < lines.Count; index++)
      canvas.Write(lines[index], corner + new Vector2(PADDING, PADDING + index * font.LineHeight), _text);
  }
}
