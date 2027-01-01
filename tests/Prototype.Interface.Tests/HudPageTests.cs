// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Interface.Tests;

public sealed class HudPageTests {
  private readonly TestPlayer _player = new(Page.Hud);

  private HudState State => _player.Stage.Hud.State;

  [Fact]
  public void TheButtonsChangeTheState() {
    _player.Press(Key.Right, Key.Enter);
    Assert.True(State.Health < HudState.MAXIMUM);
    _player.Press(Key.Right, Key.Enter);
    Assert.Equal(HudState.MAXIMUM, State.Health);
    _player.Press(Key.Right, Key.Enter);
    Assert.True(State.Points > 0);
  }

  [Fact]
  public void WarnsWhenTheHealthIsLow() {
    while (State.Health > HudState.LOW) State.Hit();

    // The notices are gone, and only the warning is left.
    _player.Run(frames: 100);
    var low = _player.Draw().Count;
    State.Heal();
    _player.Run(frames: 100);
    Assert.True(_player.Draw().Count < low);
  }

  [Fact]
  public void TheNameFollowsTheTarget() {
    var before = GetTarget();
    _player.Run(frames: 10);
    var after = GetTarget();
    Assert.NotEqual(before.Target, after.Target);
    // Everything is drawn on whole pixels.
    Assert.True(Vector2.Distance(before.Name - before.Target, after.Name - after.Target) < 2);
  }

  [Fact]
  public void NothingMovesWhileAnotherPageIsOpen() {
    _player.Press(Key.Up, Key.Enter);
    Assert.NotEqual(Page.Hud, _player.Stage.Page);
    var target = State.Target;
    _player.Run(frames: 10);
    Assert.Equal(target, State.Target);
  }

  /// <summary>Places of the disc, which is the only circle, and of the area behind its name.</summary>
  private (Vector2 Target, Vector2 Name) GetTarget() {
    var quads = _player.Draw();
    var disc = Assert.Single(quads, IsCircle).Area;
    var center = new Vector2(disc.X + disc.Width / 2, disc.Y + disc.Height / 2);
    var name = quads.Where(quad => quad.Radius.TopLeft > 0 && quad.Area.Bottom <= disc.Top + 1).OrderBy(quad =>
      Vector2.Distance(center, new Vector2(quad.Area.X + quad.Area.Width / 2, quad.Area.Bottom))).First().Area;
    return (center, new Vector2(name.X + name.Width / 2, name.Bottom));
  }

  private static bool IsCircle(UiQuad quad)
    => quad.Area.Width > 40 && MathF.Abs(quad.Area.Width - quad.Area.Height) < 1 &&
       quad.Radius.TopLeft * 2 >= quad.Area.Width;
}
