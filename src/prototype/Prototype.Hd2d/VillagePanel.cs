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

  private readonly static (ImageEffect Effect, string Name)[] _effects = [
    (ImageEffect.Occlusion, "Occlusion"), (ImageEffect.Bloom, "Bloom"), (ImageEffect.Fog, "Fog"),
    (ImageEffect.Air, "Light in the air"), (ImageEffect.Focus, "Depth of field"), (ImageEffect.Colors, "Colors")
  ];

  private readonly Choices _choices;
  private readonly Signal<bool> _isVisible;
  private readonly Signal<PanelPage> _page;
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
  /// <param name="page">Page that it starts with, or null to start hidden.</param>
  public VillagePanel(FontAtlas atlas, PlayerInput player, Choices choices, Readings readings,
    Func<ButtonBinding, GamepadFamily, string> getLabel, PanelPage? page) {
    ArgumentNullException.ThrowIfNull(choices);
    (_player, _choices, _readings) = (player, choices, readings);
    (_isVisible, _page) = (new Signal<bool>(page is not null), new Signal<PanelPage>(page ?? PanelPage.Scene));
    _shownAmount = new Signal<float>(choices.Amount.Value);
    _screens = new ScreenStack(atlas) { Prompts = ShowcaseTheme.CreatePrompts(getLabel) };
    // It is always open, so the focus is where the player left it when the content appears again.
    _screen = _screens.Open(new Screen(() => Compose.When(() => _isVisible.Value, ComposePanel)) { OnBack = Leave });
    if (page is not null) { _screens.Focus(_screen); }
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

  /// <summary>
  ///   The page changes, and the costs stay, so that what an effect takes is seen while it is turned off. The top does not
  ///   move, so the pages stay under the pointer.
  /// </summary>
  private Element ComposePanel()
    => Compose.Stack(Compose.Column(12, Compose.Text("The Lantern Village").Style(ShowcaseTheme.Title),
        Compose.Grid(2, 4, ComposePage("Scene", PanelPage.Scene), ComposePage("Effects", PanelPage.Effects))
          .Style(ShowcaseTheme.Pages),
        Compose.When(() => _page.Value is PanelPage.Scene, ComposeScene),
        Compose.When(() => _page.Value is PanelPage.Effects, ComposeEffects),
        Compose.Column(5, ComposeValue("Between frames", Bind.OneWay(_readings.Frame)),
          ComposeValue("CPU preparation", Bind.OneWay(_readings.Preparation)),
          ComposeValue("Draws", Bind.OneWay(_readings.Draws)),
          ComposeValue("Particles alive", Bind.OneWay(_readings.Alive)),
          ComposeValue("Memory", Bind.OneWay(_readings.Allocated))),
        Compose.Row(14, Compose.InputHint("Panel", ShowcaseActions.Panel), Compose.Spacer(),
          Compose.InputHint("Stop the time", ShowcaseActions.Pause))).Width(WIDTH).Style(ShowcaseTheme.Panel)
      .Align(Alignment.TopLeft)).Style(ShowcaseTheme.Margin);

  private Element ComposeScene()
    => Compose.Column(12,
      Compose.Grid(2, 8, ComposeFirst("Day", false), ComposeFirst("Night", true),
        ComposeChoice("Dry", _choices.IsRaining, false), ComposeChoice("Rain", _choices.IsRaining, true)),
      ComposePercentage("Particles", _shownAmount),
      Compose.Slider(Bind.TwoWay(_shownAmount), 0, VillageEffects.MOST, 0.05f, ShowcaseTheme.Slider,
        () => _choices.Amount.Value = _shownAmount.Value),
      Compose.Text("Camera").Style(ShowcaseTheme.Caption),
      Compose.Grid(2, 8, ComposeChoice("Orbit", _choices.HasPerspective, false),
        ComposeChoice("Perspective", _choices.HasPerspective, true)));

  private Element ComposeEffects()
    => Compose.Column(12, Compose.Grid(2, 8,
        _effects.Select(shown => ComposeEffect(shown.Effect, shown.Name))),
      ComposePercentage("Bloom", _choices.Bloom), ComposeStrength(_choices.Bloom),
      ComposePercentage("Fog", _choices.Fog), ComposeStrength(_choices.Fog),
      Compose.Text("Pixels").Style(ShowcaseTheme.Caption),
      Compose.Grid(3, 8, ComposeChoice("Window", _choices.Pixels, PixelSize.Window),
        ComposeChoice("Half", _choices.Pixels, PixelSize.Half),
        ComposeChoice("Large", _choices.Pixels, PixelSize.Large)));

  private Element ComposePage(string text, PanelPage page)
    => Compose.Button(text, () => _page.Value = page).Style(ShowcaseTheme.Page)
      .Selected(Bind.OneWay(() => _page.Value == page));

  /// <summary>A button that is marked while its effect is on. The first one has the focus when the panel opens.</summary>
  private Element ComposeEffect(ImageEffect effect, string name) {
    var isOn = _choices.Effects[(int)effect];
    var button = Compose.Button(name, () => isOn.Value = !isOn.Value).Style(ShowcaseTheme.Button)
      .Selected(Bind.OneWay(isOn));
    return effect == _effects[0].Effect ? button.InitialFocus() : button;
  }

  private static Element ComposeStrength(Signal<float> strength)
    => Compose.Slider(Bind.TwoWay(strength), 0, ImageMix.MOST, 0.05f, ShowcaseTheme.Slider);

  private static Element ComposePercentage(string name, Signal<float> value)
    => ComposeValue(name, Bind.OneWay(() => Format($"{value.Value * 100:F0}%")));

  /// <summary>The first choice of the panel, whose current answer has the focus when it opens.</summary>
  private Element ComposeFirst(string text, bool answer) {
    var button = ComposeChoice(text, _choices.IsNight, answer);
    return _choices.IsNight.Value == answer ? button.InitialFocus() : button;
  }

  /// <summary>A button that is one of the answers of a choice.</summary>
  private static Element ComposeChoice<T>(string text, Signal<T> choice, T answer) where T : struct
    => Compose.Button(text, () => choice.Value = answer).Style(ShowcaseTheme.Button)
      .Selected(Bind.OneWay(() => EqualityComparer<T>.Default.Equals(choice.Value, answer)));

  private static Element ComposeValue(string name, Binding<string> value)
    => Compose.Row(8, Compose.Text(name).Style(ShowcaseTheme.Caption), Compose.Spacer(), Compose.Text(value));

  private static string Format(FormattableString text)
    => text.ToString(CultureInfo.InvariantCulture);
}
