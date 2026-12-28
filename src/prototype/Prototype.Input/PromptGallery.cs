// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Input;

/// <summary>Screen with every key, button, and stick, to compare the symbols and the names of each family.</summary>
/// <param name="screens">Screens of the showcase.</param>
/// <param name="player">Input of the player.</param>
public sealed class PromptGallery(ScreenStack screens, PlayerInput player) {
  private const float NAME_WIDTH = 180;
  private Screen? _screen;

  /// <summary>Whether the screen is open.</summary>
  public bool IsOpen => _screen is { IsOpen: true };

  /// <summary>Opens the screen, unless it is already open.</summary>
  public void Open() {
    if (!IsOpen) { _screen = screens.Open(new Screen(ComposeScreen) { IsModal = true }); }
  }

  private Element ComposeScreen()
    => Compose.Stack(Compose.Column(20, Compose.Text("Symbols").Style(ShowcaseTheme.Title),
          Compose.Row(48, ComposeDevice("Keyboard and mouse", InputDevice.KeyboardAndMouse),
            ComposeDevice("Controller", InputDevice.Gamepad)),
          Compose.Row(12, FamilyButton.Compose(player).InitialFocus(),
            Compose.Button("Close", () => screens.Close(_screen!)).Style(ShowcaseTheme.Button)))
        .Style(ShowcaseTheme.Dialog).Align(Alignment.Center))
      .Style(ShowcaseTheme.Veil);

  private static Element ComposeDevice(string name, InputDevice device)
    => Compose.Column(12, [
      Compose.Text(name), .. GalleryActions.Groups.Where(group => group.Device == device).Select(ComposeGroup)
    ]).Align(Alignment.TopLeft);

  private static Element ComposeGroup(PromptGroup group)
    => Compose.Row(12, Compose.Text(group.Name).Style(ShowcaseTheme.Caption).Width(NAME_WIDTH).Align(Alignment.TopLeft),
      Compose.Column(8, group.Rows.Select(row
        => Compose.Row(14, row.Select(action => Compose.InputBindings(action, group.Device))))));
}
