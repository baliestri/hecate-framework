// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class TextFieldTests {
  private readonly TextField _field = new(8);
  private readonly InputState _input = new();

  [Fact]
  public void EditsAtTheCaret() {
    Type("abd");
    Press(Key.Left);
    Type("c");
    Assert.Equal(("abcd", 3), (_field.Text, _field.Caret));
    Press(Key.Backspace);
    Press(Key.Delete);
    Assert.Equal(("ab", 2), (_field.Text, _field.Caret));
    Press(Key.Home);
    Press(Key.Backspace);
    Press(Key.Right);
    Type("ç");
    Assert.Equal("açb", _field.Text);
    Press(Key.End);
    Press(Key.Delete);
    Assert.Equal(("açb", 3), (_field.Text, _field.Caret));
  }

  [Fact]
  public void IgnoresControlCharactersAndWhatDoesNotFit() {
    Type("ab\n\tcdefghij");
    Assert.Equal("abcdefgh", _field.Text);
  }

  [Fact]
  public void NeverSplitsASurrogatePair() {
    Type("a😀");
    Press(Key.Left);
    Assert.Equal(1, _field.Caret);
    Press(Key.Right);
    Press(Key.Backspace);
    Assert.Equal("a", _field.Text);
    Type("bcdefg😀");
    Assert.Equal("abcdefg", _field.Text);
  }

  [Fact]
  public void ClearRemovesEverything() {
    Type("abc");
    _field.Clear();
    Assert.Equal(("", 0), (_field.Text, _field.Caret));
  }

  [Theory]
  [InlineData(Key.End)]
  [InlineData(Key.Home)]
  public void DrawingKeepsTheCaretInsideTheArea(Key key) {
    Type("abcdefga");
    Press(key);
    var canvas = new Canvas(TestFont.Create());
    canvas.Begin(new Vector2(600, 400));
    var area = new RectangleF(100, 0, 45, 20);
    _field.Draw(canvas, area, Vector4.One);
    Assert.Equal(5, canvas.Quads.Count); // Four characters and the caret.
    Assert.All(canvas.Quads, quad => Assert.InRange(quad.Area.X, area.Left, area.Right));
  }

  private void Type(string text) {
    _input.BeginFrame();
    _input.AddText(text);
    _field.Update(_input);
  }

  private void Press(Key key) {
    _input.BeginFrame();
    _input.SetKey(key, true);
    _field.Update(_input);
    _input.SetKey(key, false);
  }
}
