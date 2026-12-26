// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.Tests.Input;

public sealed class InputStateTests {
  [Fact]
  public void PressLastsOneFrameAndHoldPersists() {
    var input = new InputState();
    input.SetKey(Key.Q, true);
    Assert.True(input.WasPressed(Key.Q));
    input.BeginFrame();
    input.SetKey(Key.Q, true);
    Assert.False(input.WasPressed(Key.Q));
    Assert.True(input.IsDown(Key.Q));
  }

  [Fact]
  public void ClickLastsOneFrame() {
    var input = new InputState();
    input.Click(PointerButton.Left);
    Assert.True(input.WasClicked(PointerButton.Left));
    Assert.False(input.WasClicked(PointerButton.Right));
    input.BeginFrame();
    Assert.False(input.WasClicked(PointerButton.Left));
  }

  [Fact]
  public void HeldKeysAreTypedAgainWhenTheyRepeat() {
    var input = new InputState();
    input.SetKey(Key.Backspace, true);
    Assert.True(input.WasTyped(Key.Backspace));
    input.BeginFrame();
    Assert.False(input.WasTyped(Key.Backspace));
    input.SetKey(Key.Backspace, true);
    Assert.True(input.WasTyped(Key.Backspace));
  }

  [Fact]
  public void TextLastsOneFrame() {
    var input = new InputState();
    input.AddText("ol");
    input.AddText("á");
    Assert.Equal("olá", input.Text);
    input.BeginFrame();
    Assert.Empty(input.Text);
  }

  [Fact]
  public void QuickTapIsNotLost() {
    var input = new InputState();
    input.SetKey(Key.E, true);
    input.SetKey(Key.E, false);
    Assert.True(input.WasPressed(Key.E));
    Assert.False(input.IsDown(Key.E));
  }

  [Fact]
  public void LosingFocusReleasesKeysAndWheelResetsEachFrame() {
    var input = new InputState();
    input.SetKey(Key.Q, true);
    input.AddWheel(1);
    input.AddWheel(0.5f);
    Assert.Equal(1.5f, input.Wheel);
    input.ReleaseAll();
    input.BeginFrame();
    Assert.False(input.IsDown(Key.Q));
    Assert.Equal(0, input.Wheel);
  }
}
