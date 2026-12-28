// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.UI.Elements;

/// <summary>Single line of text that the player edits while it has the focus.</summary>
internal sealed class TextFieldElement : TextLineElement {
  private readonly Slot _slot;
  private readonly TwoWayBinding<string> _text;

  internal TextFieldElement(TwoWayBinding<string> text, int maximumLength, Action? onSubmit)
    : this(text, new LineEditor(maximumLength), onSubmit) {
  }

  private TextFieldElement(TwoWayBinding<string> text, LineEditor editor, Action? onSubmit) : base(editor) {
    (_text, Editor, OnSubmit) = (text, editor, onSubmit);
    _slot = AddSlot(text.Source, editor.Set);
  }

  internal override bool IsControl => true;

  internal LineEditor Editor { get; }

  /// <summary>What the player does after writing, or null.</summary>
  internal Action? OnSubmit { get; }

  private protected override bool ShowsCaret => IsFocused;

  /// <summary>Handles the keyboard of a frame.</summary>
  internal void Edit(InputState input) {
    var previous = Editor.Text;
    Editor.Update(input);
    Write(previous);
  }

  /// <summary>Handles a button of the controller.</summary>
  internal void Edit(TextCommand command) {
    var previous = Editor.Text;
    switch (command) {
      case TextCommand.Delete: Editor.DeleteBack(); break;
      case TextCommand.Space: Editor.Insert(" "); break;
      case TextCommand.Back: Editor.MoveBack(); break;
      case TextCommand.Forward: Editor.MoveForward(); break;
      default: throw new ArgumentOutOfRangeException(nameof(command), command, null);
    }

    Write(previous);
  }

  internal void Insert(string text) {
    var previous = Editor.Text;
    Editor.Insert(text);
    Write(previous);
  }

  /// <summary>Gives the text to the game, if it is not the previous one.</summary>
  private void Write(string previous) {
    if (string.Equals(Editor.Text, previous, StringComparison.Ordinal)) { return; }

    _text.Write(Editor.Text);
    // The game may keep something else, such as only the digits.
    Editor.Set(_text.Source.Read());
    _slot.Forget();
  }
}
