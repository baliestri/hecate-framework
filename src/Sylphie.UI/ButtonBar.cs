// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI;

/// <summary>Buttons side by side, centered at the bottom of an area and split in rows when they do not fit.</summary>
/// <param name="font">Font that measures the labels.</param>
/// <param name="labels">Text of each button.</param>
public sealed class ButtonBar(Font font, IReadOnlyList<string> labels) {
  private const float GAP = 8;
  private const float HORIZONTAL_PADDING = 14;
  private const float VERTICAL_PADDING = 7;
  private readonly RectangleF[] _areas = new RectangleF[labels.Count];

  /// <summary>Top of the highest row, after the last arrangement.</summary>
  public float Top { get; private set; }

  /// <summary>Places the buttons. Call when the area changes, before the other methods.</summary>
  public void Arrange(RectangleF area) {
    var widths = labels.Select(label => MathF.Ceiling(font.Measure(label) + HORIZONTAL_PADDING * 2)).ToArray();
    var rows = Split(widths, area.Width);
    var height = MathF.Ceiling(font.LineHeight + VERTICAL_PADDING * 2);
    Top = MathF.Round(area.Bottom - rows.Count * height - (rows.Count - 1) * GAP);
    for (var row = 0; row < rows.Count; row++) {
      var (start, end) = rows[row];
      var x = MathF.Round(area.X + (area.Width - widths[start..end].Sum() - (end - start - 1) * GAP) / 2);
      for (var index = start; index < end; index++) {
        _areas[index] = new RectangleF(x, Top + row * (height + GAP), widths[index], height);
        x += widths[index] + GAP;
      }
    }
  }

  /// <summary>Returns the index of the button at a point, or null.</summary>
  public int? Find(Vector2 point) {
    var index = Array.FindIndex(_areas, area => area.Contains(point.X, point.Y));
    return index < 0 ? null : index;
  }

  /// <summary>
  ///   Draws the buttons, highlighting the one under the pointer and the selected one, by their indices.
  /// </summary>
  public void Draw(Canvas canvas, ButtonStyle style, int? hovered, int? selected) {
    ArgumentNullException.ThrowIfNull(canvas);
    ArgumentNullException.ThrowIfNull(style);
    for (var index = 0; index < _areas.Length; index++) {
      var area = _areas[index];
      var fill = index == selected ? style.SelectedFill : index == hovered ? style.HoveredFill : style.Fill;
      canvas.Fill(area, fill, area.Height / 2);
      canvas.Write(labels[index], new Vector2(area.X + HORIZONTAL_PADDING, area.Y + VERTICAL_PADDING), style.Text);
    }
  }

  private static List<(int Start, int End)> Split(float[] widths, float limit) {
    var rows = new List<(int Start, int End)>();
    var (start, used) = (0, 0f);
    for (var index = 0; index < widths.Length; index++) {
      if (index > start &&
          used + widths[index] > limit) {
        rows.Add((start, index));
        (start, used) = (index, 0);
      }

      used += widths[index] + GAP;
    }

    rows.Add((start, widths.Length));
    return rows;
  }
}
