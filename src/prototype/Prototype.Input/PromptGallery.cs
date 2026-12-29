// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Input;

/// <summary>Screen with every key, button, and stick, to compare the symbols and the names of each family.</summary>
/// <param name="screens">Screens of the showcase.</param>
/// <param name="player">Input of the player.</param>
public sealed class PromptGallery(ScreenStack screens, PlayerInput player) {
  private const float NAME_WIDTH = 180;

  private readonly Signal<GalleryPage> _page = new(GalleryPage.Catalog);
  private Screen? _screen;

  /// <summary>Whether the screen is open.</summary>
  public bool IsOpen => _screen is { IsOpen: true };

  /// <summary>What the screen shows.</summary>
  public GalleryPage Page {
    get => _page.Value;
    set => _page.Value = value;
  }

  /// <summary>Opens the screen, unless it is already open.</summary>
  public void Open() {
    if (!IsOpen) { _screen = screens.Open(new Screen(ComposeScreen) { IsModal = true }); }
  }

  private Element ComposeScreen()
    => Compose.Stack(Compose.Column(20, Compose.Text("Symbols").Style(ShowcaseTheme.Title),
          Compose.When(() => Page == GalleryPage.Catalog, ComposeCatalog),
          Compose.When(() => Page == GalleryPage.Examples, PromptExamples.ComposeScenes),
          Compose.When(() => Page == GalleryPage.Backgrounds, PromptBackgrounds.ComposeTiles),
          Compose.When(() => Page == GalleryPage.Sizes, ComposeSizes),
          Compose.Row(12, FamilyButton.Compose(player).InitialFocus(),
            Compose.Button(Bind.OneWay(() => $"Page: {Page}"), ShowNext).Style(ShowcaseTheme.Button).Width(240),
            Compose.Button("Close", () => screens.Close(_screen!)).Style(ShowcaseTheme.Button)))
        .Style(ShowcaseTheme.Dialog).Align(Alignment.Center))
      .Style(ShowcaseTheme.Veil);

  private void ShowNext()
    => Page = (GalleryPage)(((int)Page + 1) % Enum.GetValues<GalleryPage>().Length);

  private static Element ComposeCatalog()
    => Compose.Row(48, ComposeDevice("Keyboard and mouse", InputDevice.KeyboardAndMouse),
      ComposeDevice("Controller", InputDevice.Gamepad));

  private static Element ComposeSizes()
    => Compose.Column(24, ShowcaseTheme.Sizes.Select(size => Compose.Row(12,
      Compose.Text($"{size.Height} px").Style(ShowcaseTheme.Caption).Width(100).Align(Alignment.Left),
      Compose.Column(10, Enum.GetValues<InputDevice>().Select(device => Compose.Row(16,
        GalleryActions.Samples.Select(action => Compose.InputBindings(action, device))))).Style(size.Text))));

  private static Element ComposeDevice(string name, InputDevice device)
    => Compose.Column(12, [
      Compose.Text(name), .. GalleryActions.Groups.Where(group => group.Device == device).Select(ComposeGroup)
    ]).Align(Alignment.TopLeft);

  private static Element ComposeGroup(PromptGroup group)
    => Compose.Row(12, Compose.Text(group.Name).Style(ShowcaseTheme.Caption).Width(NAME_WIDTH).Align(Alignment.TopLeft),
      Compose.Column(8, group.Rows.Select(row
        => Compose.Row(14, row.Select(action => Compose.InputBindings(action, group.Device))))));
}
