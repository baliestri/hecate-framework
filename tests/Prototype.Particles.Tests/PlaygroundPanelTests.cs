// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;

namespace Prototype.Particles.Tests;

public sealed class PlaygroundPanelTests {
  private const float RATE = 469;
  private const float SPEED = 537;
  private const float LEFT = 44;

  private const float RIGHT = 443;

  // Places in a window of 1920 by 1080, from a capture of the panel.
  private readonly static Vector2 _altar = new(346, 300);
  private readonly static Vector2 _day = new(108, 579);
  private readonly static Vector2 _pause = new(141, 629);
  private readonly static Vector2 _reset = new(346, 629);
  private readonly static Vector2 _scene = new(1200, 500);

  [Fact]
  public void ThePointerUsesEveryControl() {
    var player = new TestPlayer();
    player.Click(_altar);
    Assert.Equal(ParticlePreset.Altar, player.Playground.Preset.Value);
    player.Click(_day);
    Assert.Equal(SceneLight.Day, player.Playground.Light.Value);
    player.Click(new Vector2(RIGHT, RATE));
    Assert.Equal(2, player.Playground.Rate.Value, 3);
    player.Click(new Vector2(LEFT, SPEED));
    Assert.Equal(0, player.Playground.Speed.Value, 3);
    player.Click(_pause);
    Assert.True(player.Playground.IsPaused.Value);
    Assert.True(player.Playground.Stage.AliveCount > 0);
    player.Click(_reset);
    Assert.Equal(0, player.Playground.Stage.AliveCount); // The time is stopped, so no one is born.
  }

  [Fact]
  public void TheKeyboardUsesEveryControl() {
    var player = new TestPlayer();
    // From the current preset, the buttons and the sliders follow each other from the top to the bottom.
    player.Press(Key.Down, Key.Right, Key.Enter);
    Assert.Equal(ParticlePreset.Altar, player.Playground.Preset.Value);
    player.Press(Key.Down, Key.Down, Key.Down, Key.Right);
    Assert.Equal(1.05f, player.Playground.Rate.Value, 3);
    player.Press(Key.Down, Key.Left);
    Assert.Equal(0.9f, player.Playground.Speed.Value, 3);
    player.Press(Key.Down, Key.Left, Key.Left, Key.Enter);
    Assert.Equal(SceneLight.Day, player.Playground.Light.Value);
    player.Press(Key.Down, Key.Enter);
    Assert.True(player.Playground.IsPaused.Value);
    player.Press(Key.Right, Key.Enter);
    Assert.Equal(0, player.Playground.Stage.AliveCount);
  }

  [Fact]
  public void TheControllerUsesEveryControl() {
    var player = new TestPlayer();
    player.Run(state => state.SetGamepad(true));
    player.Press(GamepadButton.DpadDown, GamepadButton.DpadRight, GamepadButton.South);
    Assert.Equal(ParticlePreset.Altar, player.Playground.Preset.Value);
    player.Press(GamepadButton.DpadDown, GamepadButton.DpadDown, GamepadButton.DpadDown, GamepadButton.DpadRight);
    Assert.Equal(1.05f, player.Playground.Rate.Value, 3);
    player.Press(GamepadButton.DpadDown, GamepadButton.DpadLeft);
    Assert.Equal(0.9f, player.Playground.Speed.Value, 3);
    player.Press(GamepadButton.DpadDown, GamepadButton.DpadLeft, GamepadButton.DpadLeft, GamepadButton.South);
    Assert.Equal(SceneLight.Day, player.Playground.Light.Value);
    player.Press(GamepadButton.DpadDown, GamepadButton.South);
    Assert.True(player.Playground.IsPaused.Value);
    player.Press(GamepadButton.DpadRight, GamepadButton.South);
    Assert.Equal(0, player.Playground.Stage.AliveCount);
  }

  [Fact]
  public void TheStickMovesTheFocus() {
    var player = new TestPlayer();
    player.Run(state => state.SetGamepad(true));
    player.Run(state => state.SetAxis(GamepadAxis.LeftX, 1));
    player.Run(state => state.SetAxis(GamepadAxis.LeftX, 0));
    player.Press(GamepadButton.South);
    Assert.Equal(ParticlePreset.Sparks, player.Playground.Preset.Value);
  }

  [Fact]
  public void DraggingTheRateOnlyChangesTheEmittersAtTheEnd() {
    var player = new TestPlayer();
    var emitter = player.Playground.Stage.Emitters[0];
    player.Point(new Vector2((LEFT + RIGHT) / 2, RATE), false);
    player.Point(new Vector2((LEFT + RIGHT) / 2, RATE), true);
    player.Point(new Vector2(RIGHT, RATE), true);
    Assert.Same(emitter, player.Playground.Stage.Emitters[0]);
    player.Point(new Vector2(RIGHT, RATE), false);
    Assert.NotSame(emitter, player.Playground.Stage.Emitters[0]);
    Assert.Equal(2, player.Playground.Rate.Value, 3);
  }

  [Fact]
  public void HiddenItTakesNothingFromThePlayer() {
    var player = new TestPlayer();
    Assert.True(player.Panel.HasFocus);
    player.Press(Key.F1);
    Assert.False(player.Panel.IsVisible);
    Assert.False(player.Panel.HasFocus);
    Assert.Equal(0, player.CountQuads());

    player.Press(Key.Right, Key.Enter, Key.Down, Key.Enter);
    player.Click(_altar);
    Assert.False(player.Panel.IsPointerOver);
    Assert.Equal(ParticlePreset.Fire, player.Playground.Preset.Value);
    player.Run(state => state.SetGamepad(true));
    player.Press(GamepadButton.DpadRight, GamepadButton.South);
    Assert.Equal(ParticlePreset.Fire, player.Playground.Preset.Value);
    Assert.False(player.Panel.IsQuitting);
  }

  [Fact]
  public void TheFocusComesBackToWhereItWas() {
    var player = new TestPlayer();
    player.Press(Key.Down, Key.Down, Key.Right);
    player.Press(Key.F1, Key.Down, Key.F1, Key.Enter);
    Assert.Equal(ParticlePreset.Order, player.Playground.Preset.Value);
  }

  [Fact]
  public void HidingItInTheMiddleOfADragLeavesTheRate() {
    var player = new TestPlayer();
    player.Point(new Vector2((LEFT + RIGHT) / 2, RATE), true);
    player.Point(new Vector2(RIGHT, RATE), true);
    player.Press(Key.F1);
    player.Point(new Vector2(RIGHT, RATE), false);
    player.Press(Key.F1);
    Assert.Equal(1, player.Playground.Rate.Value, 3);
    // The slider starts from there too.
    player.Click(new Vector2((LEFT + RIGHT) / 2, RATE));
    Assert.Equal(1, player.Playground.Rate.Value, 3);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void EscapeClosesTheProgram(bool isVisible) {
    var player = new TestPlayer("--panel", isVisible ? "on" : "off");
    player.Press(Key.Escape);
    Assert.True(player.Panel.IsQuitting);
  }

  [Fact]
  public void TheControllerLeavesThePanelAndNotTheProgram() {
    var player = new TestPlayer();
    player.Run(state => state.SetGamepad(true));
    player.Press(GamepadButton.East);
    Assert.False(player.Panel.IsVisible);
    player.Press(GamepadButton.East);
    Assert.False(player.Panel.IsQuitting);
    player.Press(GamepadButton.Start);
    Assert.True(player.Panel.IsVisible);
  }

  [Fact]
  public void TheWheelOverThePanelIsNotForTheCamera() {
    var player = new TestPlayer();
    var height = player.Playground.Camera.Height;
    player.Point(_reset, false);
    player.Run(state => state.AddWheel(-2));
    Wait(player);
    Assert.Equal(height, player.Playground.Camera.Height, 3);
    player.Point(_scene, false);
    player.Run(state => state.AddWheel(-2));
    Wait(player);
    Assert.NotEqual(height, player.Playground.Camera.Height, 3);
  }

  private static void Wait(TestPlayer player) {
    for (var frame = 0; frame < 40; frame++) player.Run();
  }
}
