// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Text in as many lines as it needs.</summary>
internal sealed class TextElement : RevealElement {
  private readonly List<string> _lines = [];
  private Font? _font;
  private PointF _position;
  private string _text = "";

  internal TextElement() { }

  internal TextElement(Binding<string> text)
    => AddSlot(text, SetText);

  internal void SetText(string text) {
    _text = text;
    InvalidateMeasure();
    StartRevealing();
  }

  private protected override int CountCharacters() {
    var count = 0;
    foreach (var _ in _text.EnumerateRunes()) count++;

    return count;
  }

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
    var look = FindText();
    var left = Revealed;
    for (var index = 0; index < _lines.Count && left > 0; index++)
      look.Draw(canvas, _font!, Take(_lines[index], ref left),
        new Vector2(_position.X, _position.Y + index * _font!.LineHeight * Stretch), Scale, Stretch);
  }
}
