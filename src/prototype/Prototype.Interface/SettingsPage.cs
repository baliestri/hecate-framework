// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.Core;
using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>Options of a pretended game, which it saves only when the player finishes a change.</summary>
/// <remarks>Every control ends at the same edge, so going down does not skip any of them.</remarks>
public sealed class SettingsPage {
  private const float NAME_WIDTH = 220;
  private const float NUMBER_WIDTH = 70;
  private const float WIDTH = 760;

  private readonly Signal<float> _brightness = new(1);
  private readonly Signal<int> _distance = new(12);
  private readonly Signal<bool> _isFullscreen = new(false);
  private readonly Signal<float> _master = new(0.75f);
  private readonly Signal<float> _music = new(0.45f);
  private readonly Signal<int> _saves = new(0);

  /// <summary>Volume of everything, from 0 to 1.</summary>
  public float Master => _master.Value;

  /// <summary>Volume of the music, from 0 to 1.</summary>
  public float Music => _music.Value;

  /// <summary>Whether the game would take the whole screen.</summary>
  public bool IsFullscreen => _isFullscreen.Value;

  /// <summary>How far the game would draw.</summary>
  public int Distance => _distance.Value;

  /// <summary>How many times the options were saved.</summary>
  public int Saves => _saves.Value;

  /// <summary>Composes the page.</summary>
  public Element ComposePage()
    => Compose.Column(20, Compose.Text("Settings").Style(ShowcaseTheme.Title),
      ComposeGroup("Audio", ComposeVolume("Master", _master), ComposeVolume("Music", _music)),
      ComposeGroup("Display",
        ComposeRow("Fullscreen", Compose.Spacer(),
          Compose.Text(Bind.OneWay(() => _isFullscreen.Value ? "On" : "Off")).Align(Alignment.Right),
          // A toggle has nothing to wait for, so it saves as it changes.
          Compose.Toggle(Bind.TwoWay(() => _isFullscreen.Value, value =>
          {
            _isFullscreen.Value = value;
            Save();
          }), ShowcaseTheme.Toggle).Align(Alignment.Right)),
        ComposeRow("Render distance", Compose.Spacer(),
          Compose.Stepper(Bind.TwoWay(_distance), 2, 32, 2, ShowcaseTheme.Stepper, Save).Align(Alignment.Right)),
        ComposeRow("Brightness", ComposePercentage(_brightness),
          Compose.Slider(Bind.TwoWay(_brightness), 0.5f, 1.5f, 0.1f, ShowcaseTheme.Slider, Save).Grow())),
      Compose.Text(Bind.OneWay(() => string.Create(CultureInfo.InvariantCulture, $"Times saved: {_saves.Value}")))
        .Style(ShowcaseTheme.Caption)).MaximumWidth(WIDTH);

  private static Element ComposeGroup(string name, params IEnumerable<Element> rows)
    => Compose.Column(12, [Compose.Text(name).Style(ShowcaseTheme.Caption), .. rows]).Style(ShowcaseTheme.Group);

  private static Element ComposeRow(string name, params IEnumerable<Element> content)
    => Compose.Row(16, [Compose.Text(name).Width(NAME_WIDTH).Align(Alignment.Left), .. content]);

  private static Element ComposePercentage(Signal<float> value)
    => Compose.Text(Bind.OneWay(() => string.Create(CultureInfo.InvariantCulture, $"{value.Value * 100:0}%")))
      .Width(NUMBER_WIDTH).Align(Alignment.Left);

  private Element ComposeVolume(string name, Signal<float> volume)
    => ComposeRow(name, ComposePercentage(volume),
      Compose.Slider(Bind.TwoWay(volume), 0, 1, 0.05f, ShowcaseTheme.Slider, Save).Grow());

  /// <summary>A game would write a file here.</summary>
  private void Save()
    => _saves.Value++;
}
