// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class LineEditorTests {
  private readonly LineEditor _editor = new(8);
  private readonly InputState _input = new();

  [Fact]
  public void EditsAtTheCaret() {
    Type("abd");
    Press(Key.Left);
    Type("c");
    Assert.Equal(("abcd", 3), (_editor.Text, _editor.Caret));
    Press(Key.Backspace);
    Press(Key.Delete);
    Assert.Equal(("ab", 2), (_editor.Text, _editor.Caret));
    Press(Key.Home);
    Press(Key.Backspace);
    Press(Key.Right);
    Type("ç");
    Assert.Equal("açb", _editor.Text);
    Press(Key.End);
    Press(Key.Delete);
    Assert.Equal(("açb", 3), (_editor.Text, _editor.Caret));
  }

  [Fact]
  public void IgnoresControlCharactersAndWhatDoesNotFit() {
    Type("ab\n\tcdefghij");
    Assert.Equal("abcdefgh", _editor.Text);
  }

  [Fact]
  public void NeverSplitsASurrogatePair() {
    Type("a😀");
    Press(Key.Left);
    Assert.Equal(1, _editor.Caret);
    Press(Key.Right);
    Press(Key.Backspace);
    Assert.Equal("a", _editor.Text);
    Type("bcdefg😀");
    Assert.Equal("abcdefg", _editor.Text);
  }

  private void Type(string text) {
    _input.BeginFrame();
    _input.AddText(text);
    _editor.Update(_input);
  }

  private void Press(Key key) {
    _input.BeginFrame();
    _input.SetKey(key, true);
    _editor.Update(_input);
    _input.SetKey(key, false);
  }
}
