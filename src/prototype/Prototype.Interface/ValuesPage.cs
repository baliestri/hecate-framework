// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.Core;
using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>Each control that has a value, by itself, and bars that grow in every direction.</summary>
public sealed class ValuesPage {
  private const float NAME_WIDTH = 220;
  private const float NUMBER_WIDTH = 70;
  private const float SLIDER_WIDTH = 420;
  private const float BAR_HEIGHT = 120;

  private readonly Signal<float> _amount = new(0.65f);
  private readonly Signal<int> _changes = new(0);
  private readonly Signal<bool> _isEnabled = new(true);
  private readonly Signal<bool> _isMuted = new(false);
  private readonly Signal<int> _number = new(12);
  private readonly Signal<float> _volume = new(0.4f);

  /// <summary>Value of the first slider, which the bars show.</summary>
  public float Amount => _amount.Value;

  /// <summary>Value of the slider that has a button beside it.</summary>
  public float Volume => _volume.Value;

  /// <summary>Whether the button beside the slider is on.</summary>
  public bool IsMuted => _isMuted.Value;

  /// <summary>Value of the stepper.</summary>
  public int Number => _number.Value;

  /// <summary>Whether the other controls respond.</summary>
  public bool IsEnabled => _isEnabled.Value;

  /// <summary>How many changes the player finished. Dragging from one end to the other is a single one.</summary>
  public int Changes => _changes.Value;

  /// <summary>Composes the page.</summary>
  public Element ComposePage()
    => Compose.Column(18, Compose.Text("Values").Style(ShowcaseTheme.Title),
      Compose.Text("The left and right directions change a value, and the others leave it")
        .Style(ShowcaseTheme.Caption),
      ComposeRow("Slider",
        Compose.Slider(Bind.TwoWay(_amount), 0, 1, 0.05f, ShowcaseTheme.Slider, Count).Width(SLIDER_WIDTH)
          .Enabled(Bind.OneWay(_isEnabled)).Tooltip(() => ComposeNote("In steps of 5%, by dragging or with a click")),
        ComposePercentage(_amount)),
      ComposeRow("Stepper",
        Compose.Stepper(Bind.TwoWay(_number), 2, 32, 2, ShowcaseTheme.Stepper, Count).Align(Alignment.Left)
          .Enabled(Bind.OneWay(_isEnabled))),
      Compose.Text("Beside another control, a value waits for a confirmation, so that the focus can go on")
        .Style(ShowcaseTheme.Caption),
      ComposeRow("Slider and button",
        Compose.Slider(Bind.TwoWay(_volume), 0, 1, 0.05f, ShowcaseTheme.Slider, Count, ValueNavigation.OnConfirm)
          .Width(SLIDER_WIDTH).Enabled(Bind.OneWay(() => _isEnabled.Value && !_isMuted.Value)),
        ComposePercentage(_volume),
        Compose.Button("Mute", () => _isMuted.Value = !_isMuted.Value).Style(ShowcaseTheme.Button)
          .Selected(Bind.OneWay(_isMuted))),
      ComposeRow("Toggle",
        Compose.Toggle(Bind.TwoWay(_isEnabled), ShowcaseTheme.Toggle).Align(Alignment.Left)
          .Tooltip(() => ComposeNote("Turns off the other controls")),
        Compose.Text(Bind.OneWay(() => _isEnabled.Value ? "On" : "Off")).Align(Alignment.Left)),
      Compose.Text("Bars that follow the first slider").Style(ShowcaseTheme.Caption),
      Compose.Row(24,
        Compose.Column(16, ComposeBar(FillDirection.Right), ComposeBar(FillDirection.Left)).Width(SLIDER_WIDTH)
          .Align(Alignment.Left), ComposeBar(FillDirection.Up).Height(BAR_HEIGHT),
        ComposeBar(FillDirection.Down).Height(BAR_HEIGHT)),
      Compose.Text(
          Bind.OneWay(() => string.Create(CultureInfo.InvariantCulture, $"Finished changes: {_changes.Value}")))
        .Style(ShowcaseTheme.Caption));

  private static Element ComposeRow(string name, params IEnumerable<Element> content)
    => Compose.Row(16, [Compose.Text(name).Width(NAME_WIDTH).Align(Alignment.Left), .. content]);

  private static Element ComposePercentage(Signal<float> value)
    => Compose.Text(Bind.OneWay(() => string.Create(CultureInfo.InvariantCulture, $"{value.Value * 100:0}%")))
      .Width(NUMBER_WIDTH).Align(Alignment.Left);

  private static Element ComposeNote(string text)
    => Compose.Text(text).Style(ShowcaseTheme.Note).Transition(ShowcaseTheme.Fade);

  private Element ComposeBar(FillDirection direction)
    => Compose.Progress(Bind.OneWay(_amount), ShowcaseTheme.Progress, direction);

  private void Count()
    => _changes.Value++;
}
