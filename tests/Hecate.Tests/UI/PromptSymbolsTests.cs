// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Hecate.Input;
using Hecate.UI;

namespace Hecate.Tests.UI;

public sealed class PromptSymbolsTests {
  private readonly static InputSymbol _symbol = new(new ImageFile("a.png"));

  [Fact]
  public void ChangingOneReturnsAnotherSet() {
    var set = PromptSymbols.Empty.With(GamepadFamily.Xbox, GamepadButton.South, _symbol);
    Assert.Empty(PromptSymbols.Empty.Images);
    Assert.Equal([_symbol.Image], set.Images);
    Assert.Equal(_symbol, set.Find(GamepadButton.South, GamepadFamily.Xbox));
    Assert.Null(set.Find(GamepadButton.South, GamepadFamily.PlayStation));
    Assert.Empty(set.With(GamepadFamily.Xbox, GamepadButton.South, null).Images);
  }

  [Fact]
  public void KeysAndTheMouseHaveNoFamily() {
    var set = PromptSymbols.Empty.With(Key.E, _symbol).With(PointerButton.Left, _symbol).WithWheel(_symbol);
    Assert.All(Enum.GetValues<GamepadFamily>(), family =>
    {
      Assert.Equal(_symbol, set.Find(Key.E, family));
      Assert.Equal(_symbol, set.Find(PointerButton.Left, family));
    });
    Assert.Equal(_symbol, set.Wheel);
    Assert.Single(set.Images);
  }

  [Fact]
  public void SticksAndTheirAxesAreApart() {
    var set = PromptSymbols.Empty.With(GamepadFamily.Xbox, GamepadStick.Left, _symbol);
    Assert.Equal(_symbol, set.Find(GamepadStick.Left, GamepadFamily.Xbox));
    Assert.Null(set.Find(GamepadAxis.LeftX, GamepadFamily.Xbox));
    set = PromptSymbols.Empty.With(GamepadFamily.Xbox, GamepadAxis.LeftX, _symbol);
    Assert.Null(set.Find(GamepadStick.Left, GamepadFamily.Xbox));
    Assert.Equal(_symbol, set.Find(GamepadAxis.LeftX, GamepadFamily.Xbox));
  }

  [Fact]
  public void EveryFamilyHasTheDirectionsAndTheSticks() {
    foreach (var family in Enum.GetValues<GamepadFamily>()) {
      Assert.All([GamepadButton.DpadUp, GamepadButton.DpadDown, GamepadButton.DpadLeft, GamepadButton.DpadRight],
        button => Assert.NotNull(PromptSymbols.Default.Find(button, family)));
      Assert.All(Enum.GetValues<GamepadStick>(), stick => Assert.NotNull(PromptSymbols.Default.Find(stick, family)));
      Assert.All([GamepadAxis.LeftX, GamepadAxis.LeftY, GamepadAxis.RightX, GamepadAxis.RightY],
        axis => Assert.NotNull(PromptSymbols.Default.Find(axis, family)));
    }
  }

  [Fact]
  public void OnlyWhatIsWrittenOnAKeyOrAButtonIsNotWhole() {
    var keys = Enum.GetValues<Key>().Select(key => PromptSymbols.Default.Find(key, default));
    var pointer = Enum.GetValues<PointerButton>().Select(button => PromptSymbols.Default.Find(button, default));
    var gamepad = Enum.GetValues<GamepadFamily>().SelectMany(family
      => Enum.GetValues<GamepadButton>().Select(button => PromptSymbols.Default.Find(button, family)));
    var names = keys.Concat(pointer).Concat(gamepad).OfType<InputSymbol>().Where(symbol => !symbol.IsWhole)
      .Select(symbol => Path.GetFileNameWithoutExtension(symbol.Image.Path));
    Assert.Equal("ArrowDown ArrowLeft ArrowRight ArrowUp Circle Cross Square Triangle",
      string.Join(' ', names.Order(StringComparer.Ordinal)));
  }

  [Fact]
  public void EachKindOfButtonHasItsShape() {
    var shapes = Enum.GetValues<GamepadButton>().GroupBy(PromptFrames.GetButton).ToArray();
    Assert.Equal(5, shapes.Length);
    Assert.Equal([GamepadButton.LeftTrigger],
      shapes.Single(shape => shape.Key == PromptFrames.GetButton(GamepadButton.LeftTrigger)));
    Assert.DoesNotContain(PromptFrames.Key, shapes.Select(shape => shape.Key));
  }

  /// <summary>A pack that was made on one system is read on another.</summary>
  [Fact]
  public void TheSymbolsHaveTheSameNamesOnEverySystem()
    => Assert.All([.. PromptSymbols.Default.Images, .. PromptFrames.Images],
      image => Assert.Matches("^Symbols/[A-Za-z]+\\.png$", image.Path));

  [Fact]
  public void TheSymbolsOfTheFrameworkAreFilesThatFitInTheAtlas() {
    ImageFile[] images = [.. PromptSymbols.Default.Images, .. PromptFrames.Images];
    var atlas = new Atlas([TestScreen.Face], images);
    atlas.Update(1080, 0);
    Assert.All(images, image => Assert.Equal(128, atlas.GetImage(image).Size.Y));
    var files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Symbols"), "*.png");
    Assert.Equal(files.Select(Path.GetFileName).Order(StringComparer.Ordinal),
      images.Select(image => Path.GetFileName(image.Path)).Order(StringComparer.Ordinal));
  }
}
