// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Prototype.Particles.Tests;

public sealed class PlaygroundTests {
  [Fact]
  public void TheNumbersChooseThePresets() {
    var player = new TestPlayer();
    for (var index = 0; index < Playground.Presets.Count; index++) {
      player.Press(Key.Digit1 + index);
      Assert.Equal(Playground.Presets[index], player.Playground.Preset.Value);
      Assert.Equal(Playground.Presets[index], player.Playground.Stage.Preset);
      Assert.Equal(ParticleStage.GetDefaultLight(Playground.Presets[index]), player.Playground.Light.Value);
    }
  }

  [Fact]
  public void TheOtherShortcutsWorkWithThePanelAndWithout() {
    foreach (var panel in new[] { "on", "off" }) {
      var player = new TestPlayer("--panel", panel);
      player.Press(Key.L);
      Assert.Equal(SceneLight.Day, player.Playground.Light.Value); // After the night comes the first one.
      player.Press(Key.L);
      Assert.Equal(SceneLight.Overcast, player.Playground.Light.Value);
      player.Press(Key.T);
      Assert.True(player.Playground.IsStopped.Value && player.Playground.Stage.IsStopped);
      player.Press(Key.T);
      Assert.False(player.Playground.IsStopped.Value || player.Playground.Stage.IsStopped);
      player.Press(Key.Space);
      Assert.True(player.Playground.IsPaused.Value);
      var yaw = player.Playground.Camera.Yaw;
      player.Press(Key.E);
      Assert.NotEqual(yaw, player.Playground.Camera.Yaw);
    }
  }

  [Fact]
  public void TheControllerHasShortcutsToo() {
    var player = new TestPlayer("--panel", "off");
    player.Run(state => state.SetGamepad(true));
    player.Press(GamepadButton.West);
    Assert.True(player.Playground.IsStopped.Value);
    player.Press(GamepadButton.North);
    Assert.True(player.Playground.IsPaused.Value);
    var yaw = player.Playground.Camera.Yaw;
    player.Press(GamepadButton.LeftShoulder);
    Assert.NotEqual(yaw, player.Playground.Camera.Yaw);
  }

  [Fact]
  public void ResetOnlyStartsTheEmittersAgain() {
    var playground = new TestPlayer("--preset", "rain").Playground;
    playground.ChangeRate(0.5f);
    playground.Speed.Value = 0.3f;
    playground.Light.Value = SceneLight.Night;
    playground.Toggle();
    var stage = playground.Stage;
    playground.Restart();
    Assert.Same(stage, playground.Stage);
    Assert.Equal(0, stage.AliveCount);
    Assert.Equal((ParticlePreset.Rain, 0.5f, 0.3f, SceneLight.Night, false),
      (playground.Preset.Value, playground.Rate.Value, playground.Speed.Value, playground.Light.Value,
        playground.IsStopped.Value));
    playground.Update(0.1f);
    Assert.True(stage.AliveCount > 0);
  }

  [Fact]
  public void AnotherPresetKeepsTheRateAndTheSpeed() {
    var playground = new TestPlayer().Playground;
    playground.ChangeRate(2);
    playground.Speed.Value = 0.5f;
    playground.Show(ParticlePreset.Rain);
    Assert.Equal((2, 0.5f), (playground.Rate.Value, playground.Speed.Value));
    Assert.Equal(Effects.Rain.Rate * 2, playground.Stage.Emitters[0].Effect.Rate);
  }

  [Fact]
  public void TheSpeedChangesHowMuchTimePasses() {
    var (slow, normal) = (new TestPlayer("--preset", "rain").Playground, new TestPlayer("--preset", "rain").Playground);
    slow.Speed.Value = 0.5f;
    for (var step = 0; step < 8; step++) {
      slow.Update(0.05f);
      normal.Update(0.025f);
    }

    Assert.Equal(normal.Stage.AliveCount, slow.Stage.AliveCount);
    slow.Speed.Value = 0;
    var alive = slow.Stage.Emitters[0].Particles.ToArray();
    slow.Update(1);
    Assert.Equal(alive, slow.Stage.Emitters[0].Particles.ToArray());
  }

  [Fact]
  public void TheCameraMovesWhileTheTimeIsStopped() {
    var player = new TestPlayer();
    player.Press(Key.Space, Key.E);
    var alive = player.Playground.Stage.AliveCount;
    for (var frame = 0; frame < 10; frame++) player.Run();

    Assert.Equal(alive, player.Playground.Stage.AliveCount);
    Assert.Equal(player.Playground.Camera.Direction, player.Playground.Stage.Viewer);
  }
}
