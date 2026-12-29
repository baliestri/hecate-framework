// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.Tests.Input;

public sealed class ButtonBindingTests {
  [Fact]
  public void TextKeepsTheButtonAndTheModifiers() {
    ButtonBinding[] bindings = [
      Key.Digit1, PointerButton.Back, GamepadButton.LeftPaddle1, Key.C.With(Modifiers.Control),
      PointerButton.Left.With(Modifiers.Control | Modifiers.Shift | Modifiers.Alt)
    ];
    foreach (var binding in bindings) {
      Assert.True(ButtonBinding.TryParse(binding.ToString(), out var read));
      Assert.Equal(binding, read);
    }

    Assert.Equal("Control+Key.C", bindings[3].ToString());
  }

  [Theory]
  [InlineData("")]
  [InlineData("C")]
  [InlineData("Key.")]
  [InlineData("Key.2")]
  [InlineData("Key.A, B")]
  [InlineData("Key.Unknown")]
  [InlineData("Pointer.Q")]
  [InlineData("Super+Key.C")]
  [InlineData("+Key.C")]
  [InlineData("Gamepad.Guide")]
  [InlineData("Control+Gamepad.South")]
  public void UnknownTextIsRefused(string text)
    => Assert.False(ButtonBinding.TryParse(text, out var _));
}
