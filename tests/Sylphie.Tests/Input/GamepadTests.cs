// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;

namespace Sylphie.Tests.Input;

public sealed class GamepadTests {
  private readonly InputState _input = new();

  public GamepadTests()
    => _input.SetGamepad(true);

  [Fact]
  public void ButtonsGoDownAndUp() {
    _input.SetButton(GamepadButton.South, true);
    Assert.True(_input.WasPressed(GamepadButton.South));
    Assert.True(_input.IsDown(GamepadButton.South));
    _input.BeginFrame();
    Assert.False(_input.WasPressed(GamepadButton.South));
    _input.SetButton(GamepadButton.South, false);
    Assert.True(_input.WasReleased(GamepadButton.South));
  }

  [Theory]
  [InlineData(0.1f, 0.1f, 0, 0)]
  [InlineData(0.6f, 0, 0.5f, 0)]
  [InlineData(0, -1, 0, -1)]
  [InlineData(1, 1, 0.7071f, 0.7071f)]
  public void SticksHaveARoundDeadZone(float x, float y, float expectedX, float expectedY) {
    _input.SetAxis(GamepadAxis.LeftX, x);
    _input.SetAxis(GamepadAxis.LeftY, y);
    Assert.Equal(0, Vector2.Distance(new Vector2(expectedX, expectedY), _input.LeftStick), 0.001f);
    Assert.Equal(Vector2.Zero, _input.RightStick);
  }

  [Fact]
  public void ATriggerDoesNotFlickerAsAButton() {
    _input.SetAxis(GamepadAxis.RightTrigger, 0.45f);
    Assert.False(_input.IsDown(GamepadButton.RightTrigger));
    _input.SetAxis(GamepadAxis.RightTrigger, 0.5f);
    Assert.True(_input.WasPressed(GamepadButton.RightTrigger));
    _input.BeginFrame();
    _input.SetAxis(GamepadAxis.RightTrigger, 0.45f);
    Assert.True(_input.IsDown(GamepadButton.RightTrigger));
    Assert.Equal(0.45f, _input.RightTrigger);
    _input.SetAxis(GamepadAxis.RightTrigger, 0.4f);
    Assert.True(_input.WasReleased(GamepadButton.RightTrigger));
  }

  [Fact]
  public void DisconnectingReleasesOnlyTheController() {
    _input.SetKey(Key.W, true);
    _input.SetButton(GamepadButton.South, true);
    _input.SetAxis(GamepadAxis.LeftX, 1);
    _input.SetGamepad(false);
    Assert.False(_input.IsGamepadConnected);
    Assert.False(_input.IsDown(GamepadButton.South));
    Assert.False(_input.WasReleased(GamepadButton.South));
    Assert.Equal(Vector2.Zero, _input.LeftStick);
    Assert.True(_input.IsDown(Key.W));
  }

  [Fact]
  public void LosingTheFocusReleasesTheControllerButKeepsItConnected() {
    _input.SetButton(GamepadButton.South, true);
    _input.SetAxis(GamepadAxis.RightY, 1);
    _input.ReleaseAll();
    Assert.False(_input.IsDown(GamepadButton.South));
    Assert.Equal(Vector2.Zero, _input.RightStick);
    Assert.True(_input.IsGamepadConnected);
  }
}
