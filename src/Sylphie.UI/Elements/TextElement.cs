// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Text in as many lines as it needs.</summary>
internal sealed class TextElement : Element {
  private readonly List<string> _lines = [];
  private int _count;
  private float _elapsed;
  private Font? _font;
  private bool _isRevealing;
  private PointF _position;
  private float? _speed;
  private string _text = "";

  internal TextElement() { }

  internal TextElement(Binding<string> text)
    => AddSlot(text, SetText);

  internal void SetText(string text) {
    _text = text;
    InvalidateMeasure();
    StartRevealing();
  }

  private protected override void SetRevealSpeed(float speed)
    => _speed = speed;

  private protected override bool AdvanceMotion(float seconds) {
    _elapsed += seconds;
    _isRevealing = _isRevealing && _elapsed * _speed < _count;
    return base.AdvanceMotion(seconds) || _isRevealing;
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
    var color = FindTextColor();
    var left = _isRevealing ? (int)(_elapsed * _speed!.Value) : int.MaxValue;
    for (var index = 0; index < _lines.Count && left > 0; index++)
      canvas.Write(_font!, Take(_lines[index], ref left),
        new Vector2(_position.X, _position.Y + index * _font!.LineHeight * Stretch), color, Stretch);
  }

  /// <summary>Returns the beginning of a line, and how many characters are left for the next ones.</summary>
  private static ReadOnlySpan<char> Take(string line, ref int left) {
    var length = 0;
    foreach (var character in line.EnumerateRunes()) {
      if (left == 0) { break; }

      left--;
      length += character.Utf16SequenceLength;
    }

    return line.AsSpan(0, length);
  }

  /// <summary>A new text starts again from nothing.</summary>
  private void StartRevealing() {
    _isRevealing = _speed is not null && Screen is { IsAnimated: true };
    if (!_isRevealing) { return; }

    (_elapsed, _count) = (0, 0);
    foreach (var _ in _text.EnumerateRunes()) _count++;

    Screen!.Clock.Move(this);
  }
}
