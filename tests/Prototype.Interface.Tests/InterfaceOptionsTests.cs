// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Interface.Tests;

public sealed class InterfaceOptionsTests {
  [Fact]
  public void UsesDefaults()
    => Assert.Equal(new InterfaceOptions(1600, 900, null, Page.Buttons, InputDevice.KeyboardAndMouse),
      InterfaceOptions.Parse([]));

  [Fact]
  public void ReadsEveryOption()
    => Assert.Equal(new InterfaceOptions(1920, 1080, "page.png", Page.Layout, InputDevice.Gamepad),
      InterfaceOptions.Parse([
        "--size", "1920x1080", "--capture", "page.png", "--page", "layout", "--device", "gamepad"
      ]));

  [Theory]
  [InlineData("--page", "menu")]
  [InlineData("--page", "1")]
  [InlineData("--size", "1920")]
  [InlineData("--size", "0x1080")]
  [InlineData("--device", "mouse")]
  [InlineData("--device", "1")]
  [InlineData("--capture")]
  [InlineData("--unknown")]
  public void RejectsInvalidArguments(params string[] arguments) {
    var error = Assert.Throws<FormatException>(() => InterfaceOptions.Parse(arguments));
    Assert.Contains(arguments[0], error.Message, StringComparison.Ordinal);
  }
}
