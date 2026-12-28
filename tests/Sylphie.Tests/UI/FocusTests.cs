// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;
using Fill = Sylphie.UI.Fill;

namespace Sylphie.Tests.UI;

public sealed class FocusTests {
  private readonly List<string> _clicks = [];
  private readonly TestStack _stack = new();

  [Fact]
  public void TheFocusStartsAtTheFirstControlOrAtTheChosenOne() {
    var first = _stack.Open(CreateGrid, true);
    Assert.Equal(new PointF(0, 0), GetFocus());
    _stack.Screens.Close(first);
    _stack.Open(() => Compose.Column(CreateButton("a"), CreateButton("b").InitialFocus()), true);
    Assert.Equal(new PointF(0, 40), GetFocus());
  }

  [Fact]
  public void ArrowsMoveToTheNeighborAndStopAtTheEdge() {
    _stack.Open(CreateGrid, true);
    _stack.Press(Key.Right);
    Assert.Equal(new PointF(110, 0), GetFocus());
    _stack.Press(Key.Down);
    Assert.Equal(new PointF(110, 50), GetFocus());
    _stack.Press(Key.Down);
    Assert.Equal(new PointF(110, 50), GetFocus());
    _stack.Press(Key.Left);
    _stack.Press(Key.Up);
    Assert.Equal(new PointF(0, 0), GetFocus());
  }

  [Fact]
  public void AnAlignedControlIsBetterThanACloserOneToTheSide() {
    _stack.Open(() => Compose.Stack(Place("a", Alignment.TopLeft), Place("side", Alignment.Center),
      Place("aligned", Alignment.TopRight)), true);
    _stack.Press(Key.Right);
    _stack.Press(Key.Enter);
    Assert.Equal(["aligned"], _clicks);

    Element Place(string name, Alignment alignment) {
      return CreateButton(name).Align(alignment);
    }
  }

  [Fact]
  public void TheControllerMovesConfirmsAndGoesBack() {
    _stack.Input.SetGamepad(true);
    var screen = _stack.Open(CreateGrid, true);
    _stack.Press(GamepadButton.DpadDown);
    _stack.Press(GamepadButton.South);
    Assert.Equal(["c"], _clicks);
    _stack.Frame(() => _stack.Input.SetAxis(GamepadAxis.LeftX, 1));
    _stack.Frame(() => _stack.Input.SetAxis(GamepadAxis.LeftX, 0));
    _stack.Press(GamepadButton.South);
    Assert.Equal(["c", "d"], _clicks);
    _stack.Press(GamepadButton.East);
    Assert.False(screen.IsOpen);
  }

  [Fact]
  public void AHeldDirectionRepeatsAfterADelay() {
    _stack.Open(() => Compose.Column(Enumerable.Range(0, 9).Select(index => CreateButton($"{index}"))), true);
    _stack.Frame(() => _stack.Input.SetKey(Key.Down, true));
    Assert.Equal(40, GetFocus()!.Value.Y);
    _stack.Frame(seconds: 0.39f);
    Assert.Equal(40, GetFocus()!.Value.Y);
    _stack.Frame(seconds: 0.02f);
    Assert.Equal(80, GetFocus()!.Value.Y);
    _stack.Frame(seconds: 0.05f);
    Assert.Equal(80, GetFocus()!.Value.Y);
    _stack.Frame(seconds: 0.06f);
    Assert.Equal(120, GetFocus()!.Value.Y);
    _stack.Frame(() => _stack.Input.SetKey(Key.Down, false), 1);
    _stack.Frame(seconds: 1);
    Assert.Equal(120, GetFocus()!.Value.Y);
  }

  [Fact]
  public void AStickThatWasAlreadyTiltedHasToRestFirst() {
    _stack.Input.SetGamepad(true);
    _stack.Input.SetAxis(GamepadAxis.LeftY, -1);
    _stack.Open(CreateGrid, true);
    _stack.Frame(seconds: 1);
    Assert.Equal(new PointF(0, 0), GetFocus());
    _stack.Frame(() => _stack.Input.SetAxis(GamepadAxis.LeftY, 0));
    _stack.Frame(() => _stack.Input.SetAxis(GamepadAxis.LeftY, -1));
    Assert.Equal(new PointF(0, 50), GetFocus());
  }

  [Fact]
  public void DisabledAndRemovedControlsLoseTheFocusToTheNearest() {
    var (isEnabled, isPresent) = (new Signal<bool>(true), new Signal<bool>(true));
    _stack.Open(() => Compose.Column(CreateButton("a"), CreateButton("b"),
      Compose.When(() => isPresent.Value, () => CreateButton("c")),
      CreateButton("d").Enabled(Bind.OneWay(isEnabled)).InitialFocus()), true);
    Assert.Equal(120, GetFocus()!.Value.Y);
    isEnabled.Value = false;
    Assert.Equal(80, GetFocus()!.Value.Y);
    isPresent.Value = false;
    // The disabled one took the place of the removed one, but cannot have the focus.
    Assert.Equal(40, GetFocus()!.Value.Y);
  }

  [Fact]
  public void ClosingAScreenReturnsTheFocusToTheControlThatHadIt() {
    _stack.Open(CreateGrid, true);
    _stack.Press(Key.Right);
    var second = _stack.Open(() => CreateButton("x").Align(Alignment.Center), true);
    _stack.Press(Key.Enter);
    _stack.Press(Key.Escape);
    Assert.False(second.IsOpen);
    _stack.Press(Key.Enter);
    Assert.Equal(["x", "b"], _clicks);
  }

  [Fact]
  public void RebuildKeepsThePosition() {
    var screen = _stack.Open(CreateGrid, true);
    _stack.Press(Key.Down);
    screen.Rebuild();
    Assert.Equal(new PointF(0, 50), GetFocus());
    screen.Rebuild(() => CreateButton("only"));
    Assert.Equal(new PointF(0, 0), GetFocus());
  }

  [Fact]
  public void OtherScreensOnlyAnswerToKeysWhileTheyHaveTheFocus() {
    var hud = _stack.Open(CreateGrid);
    _stack.Press(Key.Enter);
    Assert.Equal((0, false), (_clicks.Count, _stack.Screens.HasFocus));
    _stack.Screens.Focus(hud);
    _stack.Frame();
    _stack.Press(Key.Enter);
    Assert.Equal((1, true), (_clicks.Count, _stack.Screens.HasFocus));
    _stack.Screens.Blur();
    _stack.Frame();
    _stack.Press(Key.Enter);
    Assert.Equal((1, false), (_clicks.Count, _stack.Screens.HasFocus));
    _stack.Screens.Focus(hud);
    _stack.Frame();
    _stack.Press(Key.Escape);
    Assert.Equal((true, false), (hud.IsOpen, _stack.Screens.HasFocus));
  }

  [Fact]
  public void AScreenBelowAModalOneWaitsForTheFocus() {
    var hud = _stack.Open(CreateGrid);
    var menu = _stack.Open(() => CreateButton("menu"), true);
    _stack.Screens.Focus(hud);
    _stack.Screens.Blur();
    _stack.Screens.Focus(hud);
    _stack.Press(Key.Enter);
    Assert.Equal(["menu"], _clicks);
    _stack.Screens.Close(menu);
    _stack.Frame();
    _stack.Press(Key.Enter);
    Assert.Equal(["menu", "a"], _clicks);
    _stack.Screens.Close(hud);
    Assert.Throws<ArgumentException>(() => _stack.Screens.Focus(hud));
  }

  [Fact]
  public void BackRunsTheActionOfTheScreen() {
    var count = 0;
    var screen = _stack.Screens.Open(new Screen(CreateGrid) { IsModal = true, OnBack = () => count++ });
    _stack.Frame();
    _stack.Press(Key.Escape);
    Assert.Equal((1, true), (count, screen.IsOpen));
  }

  [Fact]
  public void TheMouseHidesTheFocusAndOnlyAClickMovesIt() {
    _stack.Open(CreateGrid, true);
    _stack.MovePointer(150, 60);
    Assert.Null(GetFocus());
    // The first key only shows where the focus is.
    _stack.Press(Key.Enter);
    Assert.Equal((0, new PointF(0, 0)), (_clicks.Count, GetFocus()!.Value));
    _stack.Click(150, 60);
    Assert.Equal((1, null), (_clicks.Count, GetFocus()));
    _stack.Press(Key.Left);
    Assert.Equal(new PointF(0, 50), GetFocus());
  }

  [Fact]
  public void TheInterfaceStaysOverTheMapsOfTheGame() {
    var game = new ActionMap("Game");
    var (jump, crouch) = (game.Button("Jump", Key.Enter), game.Button("Crouch", Key.C));
    var player = new PlayerInput(_stack.Input, game, InterfaceActions.Map);
    var atlas = new Atlas([TestScreen.Face], []);
    var screens = new ScreenStack(atlas);
    atlas.Update(1080, 0);
    screens.Open(new Screen(CreateGrid) { IsModal = true });
    Frame(() => { });
    player.Activate(game);
    Frame(() => { });
    Frame(() => _stack.Input.SetKey(Key.Enter, true));
    Assert.Equal((false, 1), (player.IsDown(jump), _clicks.Count));
    Frame(() => _stack.Input.SetKey(Key.C, true));
    Assert.True(player.IsDown(crouch));

    void Frame(Action input) {
      _stack.Input.BeginFrame();
      input();
      player.Update(0);
      screens.Update(player, new Vector2(1920, 1080), 0);
    }
  }

  [Fact]
  public void NothingAnswersWhileThePlayerChoosesAButton() {
    _stack.Open(() => Compose.Button("a", () => _stack.Player.StartCapture(InterfaceActions.Confirm)).Width(100)
      .Height(40), true);
    _stack.Click(50, 20);
    Assert.True(_stack.Player.IsCapturing);
    _stack.Click(50, 20);
    Assert.False(_stack.Player.IsCapturing);
  }

  private Element CreateGrid()
    => Compose.Grid(2, 10, CreateButton("a"), CreateButton("b"), CreateButton("c"), CreateButton("d"))
      .Align(Alignment.TopLeft);

  private Element CreateButton(string name)
    => Compose.Button(Compose.Stack(), () => _clicks.Add(name)).Width(100).Height(40)
      .Style(new Style { Focused = new StyleVariation { Background = Fill.Color(0xFFFFFF) } });

  /// <summary>Returns where the only highlighted control is.</summary>
  private PointF? GetFocus()
    => _stack.Frame() is [var quad] ? quad.Area.Location : null;
}
