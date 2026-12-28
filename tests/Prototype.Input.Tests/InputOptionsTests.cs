// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Input.Tests;

public sealed class InputOptionsTests {
  [Fact]
  public void UsesDefaults()
    => Assert.Equal(new InputOptions(1600, 900, null, SimulatedDevice.Keyboard), InputOptions.Parse([]));

  [Fact]
  public void ReadsEveryOption()
    => Assert.Equal(new InputOptions(1920, 1080, "input.png", SimulatedDevice.Gamepad),
      InputOptions.Parse(["--size", "1920x1080", "--capture", "input.png", "--device", "gamepad"]));

  [Fact]
  public void ReadsThePageAndTheLook() {
    Assert.Equal((GalleryPage.Catalog, PromptLook.Default),
      (InputOptions.Parse([]).Page, InputOptions.Parse([]).Look));
    var options = InputOptions.Parse(["--page", "examples", "--look", "custom"]);
    Assert.Equal((GalleryPage.Examples, PromptLook.Custom), (options.Page, options.Look));
  }

  [Fact]
  public void ReadsTheView() {
    Assert.Equal(CaptureView.Piece, InputOptions.Parse([]).View);
    Assert.Equal(CaptureView.Piece, InputOptions.Parse(["--view", "piece"]).View);
    Assert.Equal(CaptureView.Bindings, InputOptions.Parse(["--view", "bindings"]).View);
    Assert.Equal(CaptureView.Symbols, InputOptions.Parse(["--view", "symbols"]).View);
  }

  [Fact]
  public void ReadsTheFamily() {
    Assert.Null(InputOptions.Parse([]).Family);
    Assert.Equal(GamepadFamily.PlayStation, InputOptions.Parse(["--family", "playstation"]).Family);
  }

  [Theory]
  [InlineData("--family", "sega")]
  [InlineData("--family", "1")]
  [InlineData("--view", "list")]
  [InlineData("--page", "2")]
  [InlineData("--look", "flat")]
  [InlineData("--size", "1920")]
  [InlineData("--size", "0x1080")]
  [InlineData("--device", "mouse")]
  [InlineData("--device", "1")]
  [InlineData("--capture")]
  [InlineData("--unknown")]
  public void RejectsInvalidArguments(params string[] arguments) {
    var error = Assert.Throws<FormatException>(() => InputOptions.Parse(arguments));
    Assert.Contains(arguments[0], error.Message, StringComparison.Ordinal);
  }
}
