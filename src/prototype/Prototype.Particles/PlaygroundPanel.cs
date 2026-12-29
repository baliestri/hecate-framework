// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Numerics;
using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;
using FontAtlas = Sylphie.UI.Atlas;

namespace Prototype.Particles;

/// <summary>
///   The controls and the measures at the left of the window. While it is visible, it has the keyboard and the
///   controller. While it is hidden, it takes nothing from the player.
/// </summary>
public sealed class PlaygroundPanel {
  private const float WIDTH = 440; // In pixels of a window that is 1080 pixels tall.
  private const float MAXIMUM = 2; // Of the sliders, where 1 is what the effects say.

  private readonly Signal<bool> _isVisible;
  private readonly PlayerInput _player;
  private readonly Playground _playground;
  private readonly Readings _readings;
  private readonly Screen _screen;
  private readonly ScreenStack _screens;
  private readonly Signal<float> _shownRate; // While the player drags, the emitters still have the previous one.

  /// <summary>Creates the panel.</summary>
  /// <param name="atlas">Font of the showcase.</param>
  /// <param name="player">Input of the player.</param>
  /// <param name="playground">What the controls change.</param>
  /// <param name="readings">What the measures show.</param>
  /// <param name="getLabel">Names the keys and the buttons.</param>
  /// <param name="isVisible">Whether it starts visible.</param>
  public PlaygroundPanel(FontAtlas atlas, PlayerInput player, Playground playground, Readings readings,
    Func<ButtonBinding, GamepadFamily, string> getLabel, bool isVisible) {
    ArgumentNullException.ThrowIfNull(playground);
    (_player, _playground, _readings, _isVisible) = (player, playground, readings, new Signal<bool>(isVisible));
    _shownRate = new Signal<float>(playground.Rate.Value);
    _screens = new ScreenStack(atlas) { Prompts = ShowcaseTheme.CreatePrompts(getLabel) };
    // It is always open, so the focus is where the player left it when the content appears again.
    _screen = _screens.Open(new Screen(() => Compose.When(() => _isVisible.Value, ComposePanel)) { OnBack = Leave });
    if (isVisible) { _screens.Focus(_screen); }
  }

  /// <summary>Whether things move little by little.</summary>
  public bool IsAnimated { init => _screens.IsAnimated = value; }

  /// <summary>Whether the panel is on the window.</summary>
  public bool IsVisible {
    get => _isVisible.Value;
    private set
    {
      _isVisible.Value = value;
      // What the player was still dragging when it left was not chosen.
      _shownRate.Value = _playground.Rate.Value;
      if (value) { _screens.Focus(_screen); }
      else { _screens.Blur(); }
    }
  }

  /// <summary>Whether the pointer is over the panel.</summary>
  public bool IsPointerOver => _screens.IsPointerOver;

  /// <summary>Whether the panel has the keyboard and the controller.</summary>
  public bool HasFocus => _screens.HasFocus;

  /// <summary>Whether the player asked to close the program.</summary>
  public bool IsQuitting { get; private set; }

  /// <summary>Advances a frame. Call after the updates of the atlas and of the player.</summary>
  /// <param name="size">Size of the window, in pixels.</param>
  /// <param name="seconds">Time since the previous frame.</param>
  public void Update(Vector2 size, float seconds) {
    if (_player.WasPressed(ShowcaseActions.Panel)) { IsVisible = !IsVisible; }

    if (_player.WasPressed(ShowcaseActions.Quit)) { IsQuitting = true; }

    _screens.Update(_player, size, seconds);
  }

  /// <summary>Draws the last frame.</summary>
  public void Draw(Canvas canvas)
    => _screens.Draw(canvas);

  /// <summary>The key closes the program, and the button of the controller, which is easier to press, the panel.</summary>
  private void Leave() {
    if (_player.Device == InputDevice.Gamepad) { IsVisible = false; }
    else { IsQuitting = true; }
  }

  private Element ComposePanel()
    => Compose.Stack(Compose.Column(12, Compose.Text("Particle Playground").Style(ShowcaseTheme.Title),
        Compose.Grid(2, 8, Playground.Presets.Select(ComposePreset)),
        ComposeValue("Emission rate", Bind.OneWay(() => Format($"{_shownRate.Value * 100:F0}%"))),
        Compose.Slider(Bind.TwoWay(_shownRate), 0, MAXIMUM, 0.05f, ShowcaseTheme.Slider,
          () => _playground.ChangeRate(_shownRate.Value)),
        ComposeValue("Simulation speed", Bind.OneWay(() => Format($"{_playground.Speed.Value:F1}×"))),
        Compose.Slider(Bind.TwoWay(_playground.Speed), 0, MAXIMUM, 0.1f, ShowcaseTheme.Slider),
        Compose.Grid(3, 8, Playground.Lights.Select(ComposeLight)),
        Compose.Grid(2, 8,
          ComposeButton(Bind.OneWay(() => _playground.IsPaused.Value ? "Resume" : "Pause"),
            () => _playground.IsPaused.Value = !_playground.IsPaused.Value),
          ComposeButton("Reset", _playground.Restart)),
        Compose.Column(5, ComposeValue("Particles alive", Bind.OneWay(_readings.Alive)),
          ComposeValue("Billboard draws", Bind.OneWay(_readings.Draws)),
          ComposeValue("Simulation", Bind.OneWay(_readings.Simulation)),
          ComposeValue("Sorting", Bind.OneWay(_readings.Sorting)),
          ComposeValue("CPU frame preparation", Bind.OneWay(_readings.Preparation)),
          ComposeValue("Memory without interface", Bind.OneWay(_readings.Allocated)),
          ComposeValue("Memory in total", Bind.OneWay(_readings.TotalAllocated))),
        Compose.Row(14, Compose.InputHint("Panel", ShowcaseActions.Panel),
          Compose.InputHint("Emitters", ShowcaseActions.Emitters), Compose.Spacer(),
          Compose.Text(Bind.OneWay(GetState)).Align(Alignment.Right))).Width(WIDTH).Style(ShowcaseTheme.Panel)
      .Align(Alignment.Left)).Style(ShowcaseTheme.Margin);

  private string GetState()
    => _playground.IsPaused.Value ? "Paused" : _playground.IsStopped.Value ? "Stopped" : "Running";

  private Element ComposePreset(ParticlePreset preset, int index) {
    var button = ComposeButton(Format($"{index + 1}  {preset}"), () => _playground.Show(preset))
      .Selected(Bind.OneWay(() => _playground.Preset.Value == preset));
    return preset == _playground.Preset.Value ? button.InitialFocus() : button;
  }

  private Element ComposeLight(SceneLight light)
    => ComposeButton(light.ToString(), () => _playground.Light.Value = light)
      .Selected(Bind.OneWay(() => _playground.Light.Value == light));

  private static Element ComposeButton(Binding<string> text, Action run)
    => Compose.Button(text, run).Style(ShowcaseTheme.Button);

  private static Element ComposeValue(string name, Binding<string> value)
    => Compose.Row(8, Compose.Text(name).Style(ShowcaseTheme.Caption), Compose.Spacer(), Compose.Text(value));

  private static string Format(FormattableString text)
    => text.ToString(CultureInfo.InvariantCulture);
}
