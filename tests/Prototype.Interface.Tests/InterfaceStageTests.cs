// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Interface.Tests;

public sealed class InterfaceStageTests {
  [Fact]
  public void TheMenuChangesThePage() {
    var player = new TestPlayer(Page.Buttons);
    var before = player.Draw();
    player.Press(Key.Down, Key.Enter);
    Assert.Equal(Page.Values, player.Stage.Page);
    Assert.NotEqual(before, player.Draw());
  }

  [Theory]
  [InlineData(Page.Buttons)]
  [InlineData(Page.Layout)]
  [InlineData(Page.Text)]
  [InlineData(Page.Surfaces)]
  [InlineData(Page.Values)]
  [InlineData(Page.Drag)]
  [InlineData(Page.Settings)]
  [InlineData(Page.Hud)]
  public void TheMenuStartsAtThePage(Page page) {
    var player = new TestPlayer(page);
    player.Press(Key.Enter);
    Assert.Equal(page, player.Stage.Page);
  }

  [Fact]
  public void EscapeAsksBeforeQuitting() {
    var player = new TestPlayer(Page.Buttons);
    player.Press(Key.Escape);
    Assert.False(player.Stage.IsQuitting);
    player.Press(Key.Escape, Key.Escape, Key.Enter);
    Assert.False(player.Stage.IsQuitting);
    player.Press(Key.Escape, Key.Right, Key.Enter);
    Assert.True(player.Stage.IsQuitting);
  }

  [Fact]
  public void TheMenuTurnsTheMotionOnAndOff() {
    var player = new TestPlayer(Page.Buttons);
    for (var page = 0; page < Enum.GetValues<Page>().Length; page++) player.Press(Key.Down);

    player.Press(Key.Enter);
    Assert.True(player.Stage.IsAnimated);
    player.Press(Key.Enter);
    Assert.False(player.Stage.IsAnimated);
  }

  [Theory]
  [InlineData(InputDevice.KeyboardAndMouse)]
  [InlineData(InputDevice.Gamepad)]
  public void TheSimulationUsesItsDevice(InputDevice device) {
    foreach (var page in Enum.GetValues<Page>()) {
      var player = new TestPlayer(page);
      var before = player.Draw();
      for (var frame = 0; frame < Simulation.FRAMES; frame++) {
        var current = frame;
        player.Run(state => Simulation.Play(state, page, device, current));
      }

      Assert.Equal(device, player.Input.Device);
      Assert.Equal(page, player.Stage.Page);
      Assert.NotEqual(before, player.Draw());
    }
  }
}
