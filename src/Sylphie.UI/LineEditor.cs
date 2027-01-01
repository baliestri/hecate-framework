// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Text;
using Sylphie.Input;

namespace Sylphie.UI;

/// <summary>Text of a single line and where the player is writing in it.</summary>
/// <param name="maximumLength">Largest length that the player can write.</param>
internal sealed class LineEditor(int maximumLength) {
  internal string Text { get; private set; } = "";

  /// <summary>Index in <see cref="Text" /> where typed characters enter.</summary>
  internal int Caret { get; private set; }

  /// <summary>Changes the text without moving the caret, unless it was at the end.</summary>
  internal void Set(string text) {
    var caret = Caret == Text.Length ? text.Length : Math.Min(Caret, text.Length);
    if (caret > 0 &&
        caret < text.Length &&
        char.IsLowSurrogate(text[caret])) { caret--; }

    (Text, Caret) = (text, caret);
  }

  /// <summary>Handles the typed text and the editing keys of a frame.</summary>
  internal void Update(InputState input) {
    Insert(input.Text);
    if (input.WasTyped(Key.Left)) { MoveBack(); }

    if (input.WasTyped(Key.Right)) { MoveForward(); }

    if (input.WasTyped(Key.Home)) { Caret = 0; }

    if (input.WasTyped(Key.End)) { Caret = Text.Length; }

    if (input.WasTyped(Key.Delete)) { Text = Text.Remove(Caret, GetNext() - Caret); }

    if (input.WasTyped(Key.Backspace)) { DeleteBack(); }
  }

  internal void Insert(string typed) {
    foreach (var character in typed.EnumerateRunes()) {
      if (Rune.IsControl(character) ||
          Text.Length + character.Utf16SequenceLength > maximumLength) { continue; }

      Text = Text.Insert(Caret, character.ToString());
      Caret += character.Utf16SequenceLength;
    }
  }

  internal void DeleteBack() {
    var previous = GetPrevious();
    Text = Text.Remove(previous, Caret - previous);
    Caret = previous;
  }

  internal void MoveBack()
    => Caret = GetPrevious();

  internal void MoveForward()
    => Caret = GetNext();

  /// <summary>Draws the part of the text that fits in the area, around the caret if it appears.</summary>
  /// <param name="canvas">Where to draw.</param>
  /// <param name="font">Font of the text.</param>
  /// <param name="area">Place of the line, in pixels of the window.</param>
  /// <param name="look">Look of the text. The caret only has its color.</param>
  /// <param name="scale">Pixels of the window for each one of the style.</param>
  /// <param name="stretch">How much the characters stretch.</param>
  /// <param name="showsCaret">Whether to show where the player is writing.</param>
  internal void Draw(Canvas canvas, Font font, RectangleF area, TextLook look, float scale, float stretch,
    bool showsCaret) {
    var width = area.Width / stretch;
    var caret = showsCaret ? Caret : 0;
    var start = 0;
    while (font.Measure(Text.AsSpan(start, caret - start)) > width) start++;

    var end = Text.Length;
    while (font.Measure(Text.AsSpan(start, end - start)) > width) end--;

    var top = MathF.Round(area.Y + (area.Height - font.LineHeight * stretch) / 2);
    look.Draw(canvas, font, Text.AsSpan(start, end - start), new Vector2(area.X, top), scale, stretch);
    if (!showsCaret) { return; }

    var left = MathF.Round(area.X + font.Measure(Text.AsSpan(start, caret - start)) * stretch);
    canvas.Fill(new RectangleF(left, top, 2, MathF.Round(font.LineHeight * stretch)), look.Color);
  }

  private int GetPrevious()
    => Caret > 1 && char.IsLowSurrogate(Text[Caret - 1]) ? Caret - 2 : Math.Max(Caret - 1, 0);

  private int GetNext()
    => Caret + 1 < Text.Length && char.IsHighSurrogate(Text[Caret]) ? Caret + 2 : Math.Min(Caret + 1, Text.Length);
}
