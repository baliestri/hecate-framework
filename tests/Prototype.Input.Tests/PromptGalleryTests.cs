// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Input.Tests;

public sealed class PromptGalleryTests {
  private readonly TestPlayer _player = new();

  private static IEnumerable<InputAction> Actions
    => GalleryActions.Groups.SelectMany(group => group.Rows)
      .SelectMany(row => row);

  [Fact]
  public void EveryButtonOfEveryDeviceIsThere() {
    ButtonBinding[] all = [
      .. Enum.GetValues<Key>().Select(key => (ButtonBinding)key),
      .. Enum.GetValues<PointerButton>().Select(button => (ButtonBinding)button),
      .. Enum.GetValues<GamepadButton>().Select(button => (ButtonBinding)button)
    ];
    Assert.Empty(all.Except(Actions.OfType<ButtonAction>().SelectMany(action => action.Defaults)));
  }

  [Fact]
  public void TheSticksTheirAxesAndTheWheelAreThere() {
    Assert.Equal(Enum.GetValues<GamepadStick>(),
      Actions.OfType<StickAction>().SelectMany(action => action.Defaults).Select(binding => binding.Source)
        .OfType<GamepadStick>().Distinct().Order());
    var axes = Actions.OfType<AxisAction>().SelectMany(action => action.Defaults).ToArray();
    Assert.Equal([GamepadAxis.LeftX, GamepadAxis.LeftY, GamepadAxis.RightX, GamepadAxis.RightY],
      axes.Select(binding => binding.Axis).OfType<GamepadAxis>().Order());
    Assert.Contains(AxisBinding.Wheel, axes);
  }

  [Fact]
  public void EachGroupOnlyHasItsDevice()
    => Assert.All(GalleryActions.Groups,
      group => Assert.All(group.Rows.SelectMany(row => row).OfType<ButtonAction>(),
        action => Assert.All(action.Defaults, binding => Assert.Equal(group.Device, binding.Device))));

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void OpensAndClosesWithoutQuitting(bool usesGamepad) {
    _player.Run(state => state.SetGamepad(true));
    _player.Press(usesGamepad ? GamepadButton.RightStick : Key.F2);
    Assert.True(_player.Stage.IsGalleryOpen);
    _player.Press(Key.F1);
    Assert.False(_player.Stage.IsListOpen);
    _player.Press(Key.Escape);
    Assert.False(_player.Stage.IsGalleryOpen);
    Assert.False(_player.Stage.IsQuitting);
  }

  [Fact]
  public void TheSecondButtonGoesThroughThePages() {
    _player.Press(Key.F2);
    _player.Press(Key.Right);
    var drawings = new List<UiQuad[]>();
    foreach (var page in Enum.GetValues<GalleryPage>().Append(GalleryPage.Catalog)) {
      Assert.Equal(page, _player.Stage.GalleryPage);
      drawings.Add([.. _player.Draw()]);
      _player.Press(Key.Enter);
    }

    Assert.Equal(drawings[0], drawings[^1]);
    Assert.All(drawings.Zip(drawings.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
  }

  [Theory]
  [InlineData(PromptLook.Default)]
  [InlineData(PromptLook.Custom)]
  public void WhatHasNoShapeIsAsTallAsTheOthers(PromptLook look) {
    var prompts = ShowcaseTheme.CreatePrompts((_, _) => "", look);
    Assert.Equal(prompts.Key.Padding.Top, prompts.Button.Padding.Top);
    Assert.All(Enum.GetValues<GamepadButton>(),
      button => Assert.Equal(prompts.Key.Padding.Top,
        (prompts.GetButtonStyle(button) ?? prompts.Button).Padding.Top));
  }

  [Fact]
  public void EveryExampleAndSampleHasBothDevices() {
    InputAction[] examples = [
      ExampleActions.Open, ExampleActions.Talk, ExampleActions.Map, ExampleActions.Run, ExampleActions.Move,
      ExampleActions.Jump, ExampleActions.Crouch, ExampleActions.Aim, ExampleActions.Throw, ExampleActions.Zoom,
      ExampleActions.Previous, ExampleActions.Next, ExampleActions.Confirm, ExampleActions.Back, ExampleActions.Save
    ];
    _player.Run(state => state.SetGamepad(true));
    foreach (var button in new ButtonBinding[] { Key.J, GamepadButton.LeftPaddle2 }) {
      _player.Press(button);
      Assert.All(examples, action => Assert.True(IsBound(action), $"{action} on {_player.Input.Device}"));
    }

    bool IsBound(InputAction action) {
      return action switch {
        ButtonAction press => _player.Input.GetBinding(press) is not null,
        AxisAction axis => _player.Input.GetBinding(axis) is not null,
        StickAction stick => _player.Input.GetBinding(stick) is not null,
        var _ => false
      };
    }
  }

  [Fact]
  public void TheFocusStartsAtTheChoiceOfTheSymbols() {
    _player.Press(Key.F2);
    var before = _player.Draw().ToArray();
    _player.Press(Key.Enter);
    _player.Press(Key.Enter);
    Assert.Equal(GamepadFamily.Xbox, _player.Input.PreferredGamepadFamily);
    Assert.NotEqual(before, _player.Draw());
  }
}
