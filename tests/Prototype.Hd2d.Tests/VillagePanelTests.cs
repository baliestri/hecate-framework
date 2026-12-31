// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;

namespace Prototype.Hd2d.Tests;

public sealed class VillagePanelTests {
  private const float AMOUNT = 281;
  private const float CAMERA = 356;
  private const float LEFT = 44;

  private const float RIGHT = 403;

  // Places in a window of 1920 by 1080, from a capture of the panel.
  private readonly static Vector2 _night = new(315, 159);
  private readonly static Vector2 _rain = new(315, 204);
  private readonly static Vector2 _scene = new(1200, 500);
  private readonly static Vector2 _scenePage = new(135, 105);
  private readonly static Vector2 _effectsPage = new(315, 105);

  [Fact]
  public void ThePointerUsesEveryControl() {
    var player = new TestPlayer("--panel", "scene");
    player.Click(_night);
    Assert.True(player.Stage.IsNight);
    player.Click(_rain);
    Assert.True(player.Stage.Effects.IsRaining);
    player.Click(new Vector2(RIGHT, AMOUNT));
    Assert.Equal(2, player.Stage.Effects.Amount, 3);
    player.Click(new Vector2(LEFT, AMOUNT));
    Assert.Equal(0, player.Stage.Effects.Amount, 3);
    Assert.Equal(0, player.Stage.Effects.AliveCount);
    player.Click(new Vector2(315, CAMERA));
    Assert.True(player.Camera.HasPerspective);
    player.Click(new Vector2(130, CAMERA));
    Assert.False(player.Camera.HasPerspective);
  }

  [Fact]
  public void TheKeyboardUsesEveryControl() {
    var player = new TestPlayer("--panel", "scene");
    player.Press(Key.Right, Key.Enter);
    Assert.True(player.Stage.IsNight);
    player.Press(Key.Down, Key.Enter);
    Assert.True(player.Stage.Effects.IsRaining);
    player.Press(Key.Down, Key.Right);
    Assert.Equal(1.05f, player.Stage.Effects.Amount, 3);
    player.Press(Key.Down, Key.Right, Key.Enter);
    Assert.True(player.Camera.HasPerspective);
  }

  [Fact]
  public void TheControllerUsesEveryControl() {
    var player = new TestPlayer("--panel", "scene");
    player.Run(state => state.SetGamepad(true));
    player.Press(GamepadButton.DpadRight, GamepadButton.South);
    Assert.True(player.Stage.IsNight);
    player.Press(GamepadButton.DpadDown, GamepadButton.South);
    Assert.True(player.Stage.Effects.IsRaining);
    player.Press(GamepadButton.DpadDown, GamepadButton.DpadRight);
    Assert.Equal(1.05f, player.Stage.Effects.Amount, 3);
    player.Press(GamepadButton.DpadDown, GamepadButton.DpadRight, GamepadButton.South);
    Assert.True(player.Camera.HasPerspective);
  }

  /// <summary>Each button changes its own effect, and the village shows it in the same frame.</summary>
  [Fact]
  public void ThePointerUsesEveryEffect() {
    var player = new TestPlayer("--panel", "scene");
    player.Click(_effectsPage);
    foreach (var effect in Enum.GetValues<ImageEffect>()) {
      var (row, column) = Math.DivRem((int)effect, 2);
      var button = new Vector2(130 + column * 185, 158 + row * 46);
      player.Click(button);
      Assert.Equal([effect], GetOff(player));
      player.Click(button);
      Assert.Empty(GetOff(player));
    }

    player.Click(new Vector2(RIGHT, 327));
    player.Click(new Vector2(LEFT, 395));
    Assert.Equal((2, 0), (player.Stage.Image.Bloom, player.Stage.Image.Fog));
    player.Click(new Vector2(346, 470));
    Assert.Equal(PixelSize.Large, player.Stage.Image.Pixels);
    player.Click(new Vector2(223, 470));
    Assert.Equal(PixelSize.Half, player.Stage.Image.Pixels);
    player.Click(_scenePage);
    player.Click(_night);
    Assert.True(player.Stage.IsNight);
    Assert.Empty(GetOff(player));
  }

  /// <summary>From the first control, up to the pages, and then down to the last control.</summary>
  [Fact]
  public void TheKeyboardReachesEveryEffect() {
    var player = new TestPlayer("--panel", "scene");
    player.Press(Key.Right, Key.Up, Key.Enter);
    player.Press(Key.Down, Key.Enter);
    Assert.Equal([ImageEffect.Bloom], GetOff(player));
    player.Press(Key.Enter, Key.Left, Key.Down, Key.Down, Key.Enter);
    Assert.Equal([ImageEffect.Focus], GetOff(player));
    player.Press(Key.Down, Key.Right, Key.Down, Key.Left);
    Assert.Equal((1.05f, 0.95f), (player.Stage.Image.Bloom, player.Stage.Image.Fog));
    player.Press(Key.Down, Key.Right, Key.Right, Key.Enter);
    Assert.Equal(PixelSize.Large, player.Stage.Image.Pixels);
  }

  [Fact]
  public void TheControllerReachesEveryEffect() {
    var player = new TestPlayer("--panel", "scene");
    var (start, yaw) = (player.Walker.Feet, player.Camera.Yaw);
    player.Run(state => state.SetGamepad(true));
    player.Press(GamepadButton.DpadRight, GamepadButton.DpadUp, GamepadButton.South, GamepadButton.DpadDown,
      GamepadButton.DpadDown, GamepadButton.South);
    Assert.Equal([ImageEffect.Air], GetOff(player));
    player.Press(GamepadButton.DpadDown, GamepadButton.DpadDown, GamepadButton.DpadRight);
    Assert.Equal(1.05f, player.Stage.Image.Bloom);
    player.Press(GamepadButton.DpadDown, GamepadButton.DpadDown, GamepadButton.South);
    Assert.NotEqual(PixelSize.Window, player.Stage.Image.Pixels);
    Assert.Equal((start, yaw), (player.Walker.Feet, player.Camera.Yaw));
  }

  /// <summary>On the button of another page, the focus would look like the page that is open.</summary>
  [Fact]
  public void StartsWithTheFocusOnAControlOfThePage() {
    var player = new TestPlayer("--panel", "effects");
    player.Press(Key.Enter);
    Assert.False(player.Stage.Image.IsOn(ImageEffect.Occlusion));
  }

  [Fact]
  public void TheShortcutsDoTheSameAsThePanel() {
    var player = new TestPlayer();
    player.Press(Key.L, Key.R, Key.K);
    Assert.True(player is { Stage: { IsNight: true, Effects.IsRaining: true }, Camera.HasPerspective: true });
    player.Press(Key.L, Key.R, Key.K);
    Assert.True(player is { Stage: { IsNight: false, Effects.IsRaining: false }, Camera.HasPerspective: false });
  }

  /// <summary>The left stick is for the panel or for the character, and never for both.</summary>
  [Fact]
  public void TheStickIsNeverForBoth() {
    var player = new TestPlayer("--panel", "scene");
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
    var player = new TestPlayer("--panel", "scene");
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
    var player = new TestPlayer("--panel", "scene");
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
    var player = new TestPlayer("--panel", "scene");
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
    var player = new TestPlayer("--panel", "scene");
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
  [InlineData("scene")]
  [InlineData("off")]
  public void EscapeClosesTheProgram(string panel) {
    var player = new TestPlayer("--panel", panel);
    player.Press(Key.Escape);
    Assert.True(player.Panel.IsQuitting);
  }

  [Fact]
  public void TheControllerLeavesThePanelAndNotTheProgram() {
    var player = new TestPlayer("--panel", "scene");
    player.Run(state => state.SetGamepad(true));
    player.Press(GamepadButton.East);
    Assert.False(player.Panel.IsVisible);
    player.Press(GamepadButton.East);
    Assert.False(player.Panel.IsQuitting);
  }

  [Fact]
  public void TheWheelOverThePanelIsNotForTheCamera() {
    var player = new TestPlayer("--panel", "scene");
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

  private static ImageEffect[] GetOff(TestPlayer player)
    => [.. Enum.GetValues<ImageEffect>().Where(effect => !player.Stage.Image.IsOn(effect))];

  private static void Hold(TestPlayer player, int frames, Action<InputState> change) {
    for (var frame = 0; frame < frames; frame++) player.Run(change);
  }
}
