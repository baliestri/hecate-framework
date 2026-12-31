// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Numerics;
using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;
using FontAtlas = Sylphie.UI.Atlas;

namespace Prototype.Hd2d;

/// <summary>
///   The controls and the measures at the left of the window. While it is visible, the arrows and the left stick are
///   for it, and the keys that walk still walk. While it is hidden, it takes nothing from the player.
/// </summary>
public sealed class VillagePanel {
  private const float WIDTH = 400; // In pixels of a window that is 1080 pixels tall.

  private readonly Choices _choices;
  private readonly Signal<bool> _isVisible;
  private readonly PlayerInput _player;
  private readonly Readings _readings;
  private readonly Screen _screen;
  private readonly ScreenStack _screens;
  private readonly Signal<float> _shownAmount; // While the player drags, the emitters still have the previous one.

  /// <summary>Creates the panel.</summary>
  /// <param name="atlas">Font of the showcase.</param>
  /// <param name="player">Input of the player.</param>
  /// <param name="choices">What the controls change.</param>
  /// <param name="readings">What the measures show.</param>
  /// <param name="getLabel">Names the keys and the buttons.</param>
  /// <param name="isVisible">Whether it starts visible.</param>
  public VillagePanel(FontAtlas atlas, PlayerInput player, Choices choices, Readings readings,
    Func<ButtonBinding, GamepadFamily, string> getLabel, bool isVisible) {
    ArgumentNullException.ThrowIfNull(choices);
    (_player, _choices, _readings, _isVisible) = (player, choices, readings, new Signal<bool>(isVisible));
    _shownAmount = new Signal<float>(choices.Amount.Value);
    _screens = new ScreenStack(atlas) { Prompts = ShowcaseTheme.CreatePrompts(getLabel) };
    // It is always open, so the focus is where the player left it when the content appears again.
    _screen = _screens.Open(new Screen(() => Compose.When(() => _isVisible.Value, ComposePanel)) { OnBack = Leave });
    if (isVisible) { _screens.Focus(_screen); }
    else { _screens.Blur(); }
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
      _shownAmount.Value = _choices.Amount.Value;
      if (value) { _screens.Focus(_screen); }
      else { _screens.Blur(); }
    }
  }

  /// <summary>Whether the pointer is over the panel.</summary>
  public bool IsPointerOver => _screens.IsPointerOver;

  /// <summary>Whether the panel has the arrows and the left stick.</summary>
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
    => Compose.Stack(Compose.Column(12, Compose.Text("The Lantern Village").Style(ShowcaseTheme.Title),
        Compose.Grid(2, 8, ComposeFirst("Day", false), ComposeFirst("Night", true),
          ComposeChoice("Dry", _choices.IsRaining, false),
          ComposeChoice("Rain", _choices.IsRaining, true)),
        ComposeValue("Particles", Bind.OneWay(() => Format($"{_shownAmount.Value * 100:F0}%"))),
        Compose.Slider(Bind.TwoWay(_shownAmount), 0, VillageEffects.MOST, 0.05f, ShowcaseTheme.Slider,
          () => _choices.Amount.Value = _shownAmount.Value),
        Compose.Column(5, ComposeValue("Between frames", Bind.OneWay(_readings.Frame)),
          ComposeValue("CPU preparation", Bind.OneWay(_readings.Preparation)),
          ComposeValue("Draws", Bind.OneWay(_readings.Draws)),
          ComposeValue("Particles alive", Bind.OneWay(_readings.Alive)),
          ComposeValue("Memory", Bind.OneWay(_readings.Allocated))),
        Compose.Row(14, Compose.InputHint("Panel", ShowcaseActions.Panel), Compose.Spacer(),
          Compose.InputHint("Stop the time", ShowcaseActions.Pause))).Width(WIDTH).Style(ShowcaseTheme.Panel)
      .Align(Alignment.Left)).Style(ShowcaseTheme.Margin);

  /// <summary>The first choice of the panel, whose current answer has the focus when it opens.</summary>
  private Element ComposeFirst(string text, bool answer) {
    var button = ComposeChoice(text, _choices.IsNight, answer);
    return _choices.IsNight.Value == answer ? button.InitialFocus() : button;
  }

  /// <summary>A button that is one of the two answers of a choice.</summary>
  private static Element ComposeChoice(string text, Signal<bool> choice, bool answer)
    => Compose.Button(text, () => choice.Value = answer).Style(ShowcaseTheme.Button)
      .Selected(Bind.OneWay(() => choice.Value == answer));

  private static Element ComposeValue(string name, Binding<string> value)
    => Compose.Row(8, Compose.Text(name).Style(ShowcaseTheme.Caption), Compose.Spacer(), Compose.Text(value));

  private static string Format(FormattableString text)
    => text.ToString(CultureInfo.InvariantCulture);
}
