// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Interface.Tests;

public sealed class ControlsPageTests {
  private readonly TestPlayer _player = new(Page.Controls);

  private ControlsPage Controls => _player.Stage.Controls;

  [Fact]
  public void CountsThePresses() {
    _player.Press(Key.Right, Key.Enter, Key.Enter);
    Assert.Equal(2, Controls.Count);
  }

  [Fact]
  public void ALockedButtonDoesNotCount() {
    _player.Press(Key.Right, Key.Enter, Key.Right, Key.Enter);
    Assert.True(Controls.IsLocked);
    // The focus does not stop at the locked button, so this goes to the menu, where it changes nothing.
    _player.Press(Key.Left, Key.Enter);
    Assert.Equal(1, Controls.Count);
  }

  [Fact]
  public void StartingAgainNeedsAnAnswer() {
    _player.Press(Key.Right, Key.Enter, Key.Right, Key.Right, Key.Enter);
    Assert.Equal(1, Controls.Count);
    _player.Press(Key.Enter);
    Assert.Equal(1, Controls.Count);
    _player.Press(Key.Enter, Key.Right, Key.Enter);
    Assert.Equal(0, Controls.Count);
  }

  [Fact]
  public void ChoosesAShape() {
    var before = Controls.Choice;
    _player.Press(Key.Right, Key.Down, Key.Right, Key.Enter);
    Assert.NotEqual(before, Controls.Choice);
  }

  [Fact]
  public void ExplainsTheShapeWhereThePlayerStays() {
    _player.Press(Key.Right, Key.Down);
    var before = _player.Draw();
    _player.Run(frames: 10);
    Assert.True(_player.Draw().Count > before.Count);
  }
}
