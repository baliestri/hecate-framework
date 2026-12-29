// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Interface.Tests;

public sealed class LayoutPageTests {
  private readonly TestPlayer _player = new(Page.Layout);

  private IReadOnlyList<ShapeItem> Items => _player.Stage.Layout.List.Items;

  [Fact]
  public void AddsAndShuffles() {
    var before = Items.ToArray();
    _player.Press(Key.Right, Key.Up, Key.Enter);
    Assert.NotEqual(before, Items);
    Assert.Equal(before.Length, Items.Count);
    _player.Press(Key.Left, Key.Enter);
    Assert.Equal(before.Length + 1, Items.Count);
  }

  [Fact]
  public void RaisesTheRowThatIsPressed() {
    var second = Items[1];
    _player.Press(Key.Right, Key.Down, Key.Enter);
    Assert.Equal(second, Items[0]);
  }

  [Theory]
  [InlineData(Key.Delete, null)]
  [InlineData(null, GamepadButton.North)]
  public void RemovesTheRowWithTheFocus(Key? key, GamepadButton? button) {
    var (first, count) = (Items[0], Items.Count);
    _player.Press(Key.Right);
    if (key is { } pressed) { _player.Press(pressed); }

    if (button is { } gamepad) { _player.Press(gamepad); }

    Assert.Equal(count - 1, Items.Count);
    Assert.DoesNotContain(first, Items);
  }

  [Fact]
  public void TheListStaysInsideThePage() {
    const float MARGIN = 24;
    Assert.All(_player.Draw(), quad => Assert.InRange(MathF.Min(quad.Area.Bottom, quad.Clip.Bottom), 0, 1080 - MARGIN));
  }

  [Fact]
  public void TheListFollowsTheFocusToItsEnd() {
    _player.Press(Key.Right);
    var last = Items[^1];
    for (var row = 1; row < Items.Count; row++) _player.Press(Key.Down);

    _player.Press(Key.Delete);
    Assert.DoesNotContain(last, Items);
  }
}
