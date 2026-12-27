// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Text in as many lines as it needs.</summary>
internal sealed class TextElement : Element {
  private readonly List<string> _lines = [];
  private Font? _font;
  private PointF _position;
  private string _text = "";

  internal TextElement(Binding<string> text)
    => AddSlot(text, value =>
    {
      _text = value;
      InvalidateMeasure();
    });

  /// <summary>How much the characters stretch while the fonts are not drawn for the new size of the window.</summary>
  private float Stretch => Scale / Screen!.Atlas.DrawnScale;

  private protected override Vector2 MeasureContent(float width) {
    _font = Screen!.Atlas.GetFont(FindFont());
    _lines.Clear();
    var used = 0f;
    foreach (var paragraph in _text.Split('\n')) {
      var lines = _font.Wrap(paragraph, MathF.Max(1, width / Stretch));
      // An empty paragraph still takes a line.
      if (lines.Count == 0) { _lines.Add(""); }

      foreach (var line in lines) {
        _lines.Add(line);
        used = MathF.Max(used, _font.Measure(line));
      }
    }

    return new Vector2(MathF.Ceiling(used * Stretch), MathF.Ceiling(_lines.Count * _font.LineHeight * Stretch));
  }

  private protected override void ArrangeContent(RectangleF area)
    => _position = area.Location;

  private protected override void DrawContent(Canvas canvas) {
    var color = FindTextColor();
    for (var index = 0; index < _lines.Count; index++)
      canvas.Write(_font!, _lines[index],
        new Vector2(_position.X, _position.Y + index * _font!.LineHeight * Stretch), color, Stretch);
  }
}
