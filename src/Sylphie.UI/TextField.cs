// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Text;
using Sylphie.Input;

namespace Sylphie.UI;

/// <summary>Single line of text that the player edits.</summary>
/// <param name="maximumLength">Largest length of <see cref="Text" />.</param>
public sealed class TextField(int maximumLength) {
  /// <summary>What was written so far.</summary>
  public string Text { get; private set; } = "";

  /// <summary>Index in <see cref="Text" /> where typed characters enter.</summary>
  public int Caret { get; private set; }

  /// <summary>Removes all the text.</summary>
  public void Clear()
    => (Text, Caret) = ("", 0);

  /// <summary>Handles the typed text and the editing keys of a frame.</summary>
  public void Update(InputState input) {
    ArgumentNullException.ThrowIfNull(input);
    Insert(input.Text);
    if (input.WasTyped(Key.Left)) { Caret = GetPrevious(); }

    if (input.WasTyped(Key.Right)) { Caret = GetNext(); }

    if (input.WasTyped(Key.Home)) { Caret = 0; }

    if (input.WasTyped(Key.End)) { Caret = Text.Length; }

    if (input.WasTyped(Key.Delete)) { Text = Text.Remove(Caret, GetNext() - Caret); }

    if (input.WasTyped(Key.Backspace)) {
      var previous = GetPrevious();
      Text = Text.Remove(previous, Caret - previous);
      Caret = previous;
    }
  }

  /// <summary>Draws the part of the text around the caret that fits in the area.</summary>
  public void Draw(Canvas canvas, RectangleF area, Vector4 color) {
    ArgumentNullException.ThrowIfNull(canvas);
    var font = canvas.Font;
    var start = 0;
    while (font.Measure(Text.AsSpan(start, Caret - start)) > area.Width) start++;

    var end = Text.Length;
    while (font.Measure(Text.AsSpan(start, end - start)) > area.Width) end--;

    var top = MathF.Round(area.Y + (area.Height - font.LineHeight) / 2);
    canvas.Write(Text.AsSpan(start, end - start), new Vector2(area.X, top), color);
    var caret = MathF.Round(area.X + font.Measure(Text.AsSpan(start, Caret - start)));
    canvas.Fill(new RectangleF(caret, top, 2, MathF.Round(font.LineHeight)), color);
  }

  private void Insert(string typed) {
    foreach (var character in typed.EnumerateRunes()) {
      if (Rune.IsControl(character) ||
          Text.Length + character.Utf16SequenceLength > maximumLength) { continue; }

      Text = Text.Insert(Caret, character.ToString());
      Caret += character.Utf16SequenceLength;
    }
  }

  private int GetPrevious()
    => Caret > 1 && char.IsLowSurrogate(Text[Caret - 1]) ? Caret - 2 : Math.Max(Caret - 1, 0);

  private int GetNext()
    => Caret + 1 < Text.Length && char.IsHighSurrogate(Text[Caret]) ? Caret + 2 : Math.Min(Caret + 1, Text.Length);
}
