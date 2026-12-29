// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Interface.Tests;

public sealed class TextPageTests {
  private readonly TestPlayer _player = new(Page.Text);

  private TextPage Text => _player.Stage.Text;

  [Fact]
  public void WritesANoteAndClearsTheField() {
    _player.Press(Key.Right);
    Assert.True(_player.Stage.IsEditing);
    _player.Run(state => state.AddText("  Olá  "));
    Assert.Equal("  Olá  ", Text.Draft);
    _player.Press(Key.Enter);
    Assert.Equal(["Olá"], Text.Notes.Select(note => note.Text), StringComparer.Ordinal);
    Assert.Empty(Text.Draft);
  }

  [Fact]
  public void IgnoresAnEmptyNote() {
    _player.Press(Key.Right);
    _player.Run(state => state.AddText("   "));
    _player.Press(Key.Enter);
    Assert.Empty(Text.Notes);
    Assert.Equal("   ", Text.Draft);
  }

  [Fact]
  public void LimitsTheLength() {
    _player.Press(Key.Right);
    _player.Run(state => state.AddText(new string('a', TextPage.MAXIMUM + 5)));
    Assert.Equal(TextPage.MAXIMUM, Text.Draft.Length);
  }

  [Fact]
  public void TheNewestNoteComesFirstAndAPressRemovesIt() {
    _player.Press(Key.Right);
    foreach (var text in (string[])["one", "same", "same"]) {
      _player.Run(state => state.AddText(text));
      _player.Press(Key.Enter);
    }

    Assert.Equal(["same", "same", "one"], Text.Notes.Select(note => note.Text), StringComparer.Ordinal);
    var newest = Text.Notes[0];
    _player.Press(Key.Down, Key.Enter);
    Assert.DoesNotContain(newest, Text.Notes);
    Assert.Equal(["same", "one"], Text.Notes.Select(note => note.Text), StringComparer.Ordinal);
  }

  [Fact]
  public void WritesWithTheController() {
    _player.Run(state => state.SetGamepad(true));
    var before = _player.Draw().Count;
    _player.Press(GamepadButton.DpadRight);
    Assert.True(_player.Draw().Count > before + 40);
    _player.Press(GamepadButton.South, GamepadButton.North, GamepadButton.South, GamepadButton.Start);
    Assert.Equal(["1 1"], Text.Notes.Select(note => note.Text), StringComparer.Ordinal);
  }

  [Fact]
  public void TheSpeechAppearsLittleByLittle() {
    _player.Stage.IsAnimated = true;
    _player.Run(frames: 100);
    var speech = Text.Speech;
    _player.Press(Key.Right, Key.Up, Key.Enter);
    Assert.NotEqual(speech, Text.Speech, StringComparer.Ordinal);
    var before = _player.Draw().Count;
    _player.Run(frames: 5);
    var during = _player.Draw().Count;
    Assert.True(during > before);
    _player.Run(frames: 100);
    Assert.True(_player.Draw().Count > during);
  }
}
