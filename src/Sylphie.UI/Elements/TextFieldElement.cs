// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Input;

namespace Sylphie.UI.Elements;

/// <summary>Single line of text that the player edits while it has the focus.</summary>
internal sealed class TextFieldElement : Element {
  private readonly LineEditor _editor;
  private readonly Slot _slot;
  private readonly TwoWayBinding<string> _text;
  private RectangleF _area;

  internal TextFieldElement(TwoWayBinding<string> text, int maximumLength, Action? onSubmit) {
    _editor = new LineEditor(maximumLength);
    _text = text;
    OnSubmit = onSubmit;
    _slot = AddSlot(text.Source, _editor.Set);
  }

  internal override bool IsControl => true;

  /// <summary>What the player does after writing, or null.</summary>
  internal Action? OnSubmit { get; }

  /// <summary>Handles the keyboard of a frame.</summary>
  internal void Edit(InputState input) {
    var previous = _editor.Text;
    _editor.Update(input);
    Write(previous);
  }

  /// <summary>Gives the text to the game, if it is not the previous one.</summary>
  private void Write(string previous) {
    if (string.Equals(_editor.Text, previous, StringComparison.Ordinal)) { return; }

    _text.Write(_editor.Text);
    // The game may keep something else, such as only the digits.
    _editor.Set(_text.Source.Read());
    _slot.Forget();
  }

  private protected override Vector2 MeasureContent(float width)
    => new(0, MathF.Ceiling(Screen!.Atlas.GetFont(FindFont()).LineHeight * Stretch));

  private protected override void ArrangeContent(RectangleF area)
    => _area = area;

  private protected override void DrawContent(Canvas canvas)
    => _editor.Draw(canvas, Screen!.Atlas.GetFont(FindFont()), _area, FindTextColor(), Stretch, IsFocused);
}
