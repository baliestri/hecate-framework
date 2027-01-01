// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;

namespace Sylphie.UI.Elements;

/// <summary>Text made of parts, in as many lines as it needs. Its lines break where the ones of a text would.</summary>
internal sealed class RichTextElement : RevealElement {
  private readonly static Rune _capital = new('H');
  private readonly List<Character> _characters = [];
  private readonly List<Line> _lines = [];
  private readonly List<Piece> _pieces = [];
  private Font? _font;
  private PointF _position;
  private TextRun[]? _runs;

  internal RichTextElement(Binding<TextRun[]> runs)
    => AddSlot(runs, SetRuns);

  /// <summary>Height of an image, in whole pixels of the window.</summary>
  private float ImageHeight => MathF.Max(1, MathF.Round(-_font!.GetGlyph(_capital).Offset.Y * Stretch));

  private void SetRuns(TextRun[] runs) {
    ArgumentNullException.ThrowIfNull(runs);
    foreach (var run in runs) {
      ArgumentNullException.ThrowIfNull(run, nameof(runs));
      if (run.Image is { } image) { Screen!.Atlas.Verify(image); }
    }

    // Another array with the same content is not another text.
    if (_runs is not null &&
        runs.AsSpan().SequenceEqual(_runs)) { return; }

    _runs = runs;
    InvalidateMeasure();
    StartRevealing();
  }

  private protected override void DetachChildren()
    => _runs = null;

  private protected override int CountCharacters() {
    var count = 0;
    foreach (var run in _runs!) {
      if (run.Text is null) { count++; }

      foreach (var _ in run.Text.AsSpan().EnumerateRunes()) count++;
    }

    return count;
  }

  private protected override Vector2 MeasureContent(float width) {
    _font = Screen!.Atlas.GetFont(FindFont());
    _lines.Clear();
    _pieces.Clear();
    _characters.Clear();
    width = MathF.Max(1, width / Stretch);
    var used = 0f;
    for (var index = 0; index < _runs!.Length; index++) {
      var run = _runs[index];
      if (run.Image is { } image) {
        _characters.Add(new Character(index, 0, 0, GetImageSize(image).X / Stretch, false));
        continue;
      }

      var start = 0;
      foreach (var character in run.Text.AsSpan().EnumerateRunes()) {
        var length = character.Utf16SequenceLength;
        if (character.Value == '\n') { used = MathF.Max(used, BreakParagraph(width)); }
        else {
          _characters.Add(new Character(index, start, length, _font.GetGlyph(character).Advance,
            Rune.IsWhiteSpace(character)));
        }

        start += length;
      }
    }

    used = MathF.Max(used, BreakParagraph(width));
    return new Vector2(MathF.Ceiling(used * Stretch), MathF.Ceiling(_lines.Count * _font.LineHeight * Stretch));
  }

  private protected override void ArrangeContent(RectangleF area)
    => _position = area.Location;

  private protected override void DrawContent(Canvas canvas) {
    var look = FindText();
    var left = Revealed;
    for (var index = 0; index < _lines.Count && left > 0; index++) {
      var position = new Vector2(_position.X, _position.Y + index * _font!.LineHeight * Stretch);
      // What is around the characters of a run cannot cover the ones of another.
      if (look.Shadow is not null) { DrawLine(canvas, _lines[index], position, look, Layer.Shadow, left); }

      if (look.Outline is not null) { DrawLine(canvas, _lines[index], position, look, Layer.Outline, left); }

      left = DrawLine(canvas, _lines[index], position, look, Layer.Content, left);
    }
  }

  /// <summary>Draws one layer of a line, and returns how many characters are left for the next lines.</summary>
  private int DrawLine(Canvas canvas, Line line, Vector2 position, in TextLook look, Layer layer, int left) {
    for (var index = line.Start; index < line.Start + line.Count && left > 0; index++) {
      var piece = _pieces[index];
      var run = _runs![piece.Run];
      var place = position with { X = position.X + piece.Left * Stretch };
      if (run.Image is { } image) {
        left--;
        if (layer == Layer.Content) { DrawImage(canvas, image, place, run.Color); }

        continue;
      }

      var text = Take(run.Text.AsSpan(piece.Start, piece.Length), ref left);
      switch (layer) {
        case Layer.Shadow: look.DrawShadow(canvas, _font!, text, place, Scale, Stretch); break;
        case Layer.Outline: look.DrawOutline(canvas, _font!, text, place, Scale, Stretch); break;
        case Layer.Content:
        default:
          canvas.Write(_font!, text, place,
            run.Color is { } color ? UiColor.FromRgb(color, look.Color.W) : look.Color, Stretch);
          break;
      }
    }

    return left;
  }

  private void DrawImage(Canvas canvas, ImageFile image, Vector2 position, uint? color) {
    var size = GetImageSize(image);
    var baseline = MathF.Round(position.Y + _font!.Data.Ascent * Stretch);
    canvas.Paint(Screen!.Atlas.GetImage(image, size.Y),
      new RectangleF(MathF.Round(position.X), baseline - size.Y, size.X, size.Y), UiColor.FromRgb(color ?? 0xFFFFFF));
  }

  private Vector2 GetImageSize(ImageFile image) {
    var size = Screen!.Atlas.GetImage(image).Size;
    var height = ImageHeight;
    return new Vector2(MathF.Max(1, MathF.Round(size.X * height / size.Y)), height);
  }

  /// <summary>Divides the characters in lines, forgets them, and returns the width of the widest line.</summary>
  private float BreakParagraph(float width) {
    var used = 0f;
    var rest = CollectionsMarshal.AsSpan(_characters);
    rest = TrimStart(TrimEnd(rest));
    // An empty paragraph still takes a line.
    if (rest.IsEmpty) { _lines.Add(new Line(_pieces.Count, 0)); }

    while (!rest.IsEmpty) {
      var length = GetLineLength(rest, width);
      used = MathF.Max(used, AddLine(TrimEnd(rest[..length])));
      rest = TrimStart(rest[length..]);
    }

    _characters.Clear();
    return used;
  }

  private static int GetLineLength(ReadOnlySpan<Character> characters, float width) {
    var (lastBreak, used) = (0, 0f);
    for (var index = 0; index < characters.Length; index++) {
      if (characters[index].IsSpace) { lastBreak = index; }

      used += characters[index].Advance;
      if (used > width &&
          index > 0) { return lastBreak > 0 ? lastBreak : index; }
    }

    return characters.Length;
  }

  /// <summary>Adds a line, with a piece for each run that it has, and returns its width.</summary>
  private float AddLine(ReadOnlySpan<Character> characters) {
    var (start, used) = (_pieces.Count, 0f);
    foreach (var character in characters) {
      if (_pieces.Count > start &&
          _pieces[^1].Run == character.Run) {
        _pieces[^1] = _pieces[^1] with { Length = _pieces[^1].Length + character.Length };
      }
      else { _pieces.Add(new Piece(character.Run, character.Start, character.Length, used)); }

      used += character.Advance;
    }

    _lines.Add(new Line(start, _pieces.Count - start));
    return used;
  }

  private static Span<Character> TrimStart(Span<Character> characters) {
    while (characters is [{ IsSpace: true }, ..]) characters = characters[1..];

    return characters;
  }

  private static Span<Character> TrimEnd(Span<Character> characters) {
    while (characters is [.., { IsSpace: true }]) characters = characters[..^1];

    return characters;
  }

  /// <summary>What is drawn at once in a line, from back to front.</summary>
  private enum Layer {
    Shadow,
    Outline,
    Content
  }

  /// <summary>Character of a run, or its image, which has no length.</summary>
  [StructLayout(LayoutKind.Auto)]
  private readonly record struct Character(int Run, int Start, int Length, float Advance, bool IsSpace);

  /// <summary>Part of a run in one line, at a distance from its start that does not include the stretch.</summary>
  [StructLayout(LayoutKind.Auto)]
  private readonly record struct Piece(int Run, int Start, int Length, float Left);

  /// <summary>Pieces of a line.</summary>
  [StructLayout(LayoutKind.Auto)]
  private readonly record struct Line(int Start, int Count);
}
