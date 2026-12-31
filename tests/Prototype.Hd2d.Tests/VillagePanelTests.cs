// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;

namespace Prototype.Hd2d.Tests;

public sealed class VillagePanelTests {
  private const float AMOUNT = 534;
  private const float LEFT = 44;

  private const float RIGHT = 403;

  // Places in a window of 1920 by 1080, from a capture of the panel.
  private readonly static Vector2 _night = new(315, 411);
  private readonly static Vector2 _rain = new(315, 457);
  private readonly static Vector2 _scene = new(1200, 500);

  [Fact]
  public void ThePointerUsesEveryControl() {
    var player = new TestPlayer("--panel", "on");
    player.Click(_night);
    Assert.True(player.Stage.IsNight);
    player.Click(_rain);
    Assert.True(player.Stage.Effects.IsRaining);
    player.Click(new Vector2(RIGHT, AMOUNT));
    Assert.Equal(2, player.Stage.Effects.Amount, 3);
    player.Click(new Vector2(LEFT, AMOUNT));
    Assert.Equal(0, player.Stage.Effects.Amount, 3);
    Assert.Equal(0, player.Stage.Effects.AliveCount);
  }

  [Fact]
  public void TheKeyboardUsesEveryControl() {
    var player = new TestPlayer("--panel", "on");
    player.Press(Key.Right, Key.Enter);
    Assert.True(player.Stage.IsNight);
    player.Press(Key.Down, Key.Enter);
    Assert.True(player.Stage.Effects.IsRaining);
    player.Press(Key.Down, Key.Right);
    Assert.Equal(1.05f, player.Stage.Effects.Amount, 3);
  }

  [Fact]
  public void TheControllerUsesEveryControl() {
    var player = new TestPlayer("--panel", "on");
    player.Run(state => state.SetGamepad(true));
    player.Press(GamepadButton.DpadRight, GamepadButton.South);
    Assert.True(player.Stage.IsNight);
    player.Press(GamepadButton.DpadDown, GamepadButton.South);
    Assert.True(player.Stage.Effects.IsRaining);
    player.Press(GamepadButton.DpadDown, GamepadButton.DpadRight);
    Assert.Equal(1.05f, player.Stage.Effects.Amount, 3);
  }

  [Fact]
  public void TheShortcutsDoTheSameAsThePanel() {
    var player = new TestPlayer();
    player.Press(Key.L, Key.R);
    Assert.True(player.Stage is { IsNight: true, Effects.IsRaining: true });
    player.Press(Key.L, Key.R);
    Assert.True(player.Stage is { IsNight: false, Effects.IsRaining: false });
  }

  /// <summary>The left stick is for the panel or for the character, and never for both.</summary>
  [Fact]
  public void TheStickIsNeverForBoth() {
    var player = new TestPlayer("--panel", "on");
    var start = player.Walker.Feet;
    player.Run(state => state.SetGamepad(true));
    Hold(player, 6, state => state.SetAxis(GamepadAxis.LeftX, 1));
    Assert.Equal(start, player.Walker.Feet);
    player.Run(state => state.SetAxis(GamepadAxis.LeftX, 0));
    // It moved the focus to the second button.
    player.Press(GamepadButton.South);
    Assert.True(player.Stage.IsNight);

    player.Press(GamepadButton.Start);
    Assert.False(player.Panel.IsVisible);
    Hold(player, 6, state => state.SetAxis(GamepadAxis.LeftX, 1));
    Assert.True(Vector3.Distance(start, player.Walker.Feet) > 0.3f);
  }

  /// <summary>What is held while the panel closes was for the panel.</summary>
  [Fact]
  public void NoButtonOfThePanelDoesAnythingInTheVillage() {
    var player = new TestPlayer("--panel", "on");
    player.Run(state => state.SetGamepad(true));
    var (start, yaw, height) = (player.Walker.Feet, player.Camera.Yaw, player.Camera.Height);
    player.Press(GamepadButton.DpadDown, GamepadButton.DpadUp, GamepadButton.DpadRight, GamepadButton.DpadLeft,
      GamepadButton.South, GamepadButton.East);
    Assert.False(player.Panel.IsVisible);
    Assert.Equal((start, yaw, height), (player.Walker.Feet, player.Camera.Yaw, player.Camera.Height));
    Assert.False(player.Choices.IsStopped.Value);
  }

  [Fact]
  public void TheKeysThatWalkStillWalkWithThePanel() {
    var player = new TestPlayer("--panel", "on");
    var start = player.Walker.Feet;
    Hold(player, 6, state => state.SetKey(Key.D, true));
    Assert.True(Vector3.Distance(start, player.Walker.Feet) > 0.3f);
    player.Run(state => state.SetKey(Key.D, false));
    player.Press(Key.Enter);
    Assert.False(player.Stage.IsNight); // The focus is still on the first button.
  }

  /// <summary>While the time is stopped, the panel and the camera go on.</summary>
  [Fact]
  public void StoppingTheTimeStopsOnlyTheVillage() {
    var player = new TestPlayer("--panel", "on");
    player.Press(Key.Space);
    var (start, yaw) = (player.Walker.Feet, player.Camera.Yaw);
    var particle = player.Stage.Effects.Emitters[0].Particles[0].Position;
    player.Run(state => state.SetKey(Key.D, true));
    player.Press(Key.E);
    Hold(player, 10, _ => { });
    Assert.Equal(start, player.Walker.Feet);
    Assert.Equal(particle, player.Stage.Effects.Emitters[0].Particles[0].Position);
    Assert.NotEqual(yaw, player.Camera.Yaw);
    player.Click(_night);
    Assert.True(player.Stage.IsNight);
  }

  [Fact]
  public void DraggingOnlyChangesTheEmittersAtTheEnd() {
    var player = new TestPlayer("--panel", "on");
    var emitter = player.Stage.Effects.Emitters[0];
    player.Point(new Vector2((LEFT + RIGHT) / 2, AMOUNT), false);
    player.Point(new Vector2((LEFT + RIGHT) / 2, AMOUNT), true);
    player.Point(new Vector2(RIGHT, AMOUNT), true);
    Assert.Same(emitter, player.Stage.Effects.Emitters[0]);
    player.Point(new Vector2(RIGHT, AMOUNT), false);
    Assert.NotSame(emitter, player.Stage.Effects.Emitters[0]);
  }

  [Fact]
  public void HiddenItTakesNothingFromThePlayer() {
    var player = new TestPlayer();
    Assert.False(player.Panel.HasFocus);
    Assert.Equal(0, player.CountQuads());
    player.Press(Key.Right, Key.Enter);
    player.Click(_night);
    Assert.False(player.Panel.IsPointerOver);
    Assert.False(player.Stage.IsNight);
    player.Press(Key.F1);
    Assert.True(player.Panel is { IsVisible: true, HasFocus: true });
    Assert.True(player.CountQuads() > 0);
  }

  [Theory]
  [InlineData("on")]
  [InlineData("off")]
  public void EscapeClosesTheProgram(string panel) {
    var player = new TestPlayer("--panel", panel);
    player.Press(Key.Escape);
    Assert.True(player.Panel.IsQuitting);
  }

  [Fact]
  public void TheControllerLeavesThePanelAndNotTheProgram() {
    var player = new TestPlayer("--panel", "on");
    player.Run(state => state.SetGamepad(true));
    player.Press(GamepadButton.East);
    Assert.False(player.Panel.IsVisible);
    player.Press(GamepadButton.East);
    Assert.False(player.Panel.IsQuitting);
  }

  [Fact]
  public void TheWheelOverThePanelIsNotForTheCamera() {
    var player = new TestPlayer("--panel", "on");
    var height = player.Camera.Height;
    player.Point(_rain, false);
    player.Run(state => state.AddWheel(2));
    Hold(player, 40, _ => { });
    Assert.Equal(height, player.Camera.Height, 3);
    player.Point(_scene, false);
    player.Run(state => state.AddWheel(2));
    Hold(player, 40, _ => { });
    Assert.NotEqual(height, player.Camera.Height, 3);
  }

  private static void Hold(TestPlayer player, int frames, Action<InputState> change) {
    for (var frame = 0; frame < frames; frame++) player.Run(change);
  }
}
