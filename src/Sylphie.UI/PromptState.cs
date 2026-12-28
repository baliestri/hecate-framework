// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using Sylphie.Input;

namespace Sylphie.UI;

/// <summary>What the commands on the screens of a stack depend on.</summary>
internal sealed class PromptState {
  private int _bindings;
  private int _layout;
  private PlayerInput? _player;

  /// <summary>How to show the commands, or null when the game did not say it.</summary>
  internal InputPrompts? Settings { get; init; }

  /// <summary>Changes when the commands have to be read again.</summary>
  internal int Version { get; private set; }

  private InputDevice Device { get; set; }

  internal GamepadFamily Family { get; private set; }

  internal PromptSymbols Symbols { get; private set; } = PromptSymbols.Empty;

  /// <summary>Follows the player. Until the first call, there is nothing to show.</summary>
  /// <exception cref="InvalidOperationException">The atlas has no image of a new symbol. Nothing changes.</exception>
  internal void Update(PlayerInput player, Atlas atlas) {
    if (Settings is null ||
        player == _player && player.Device == Device && player.EffectiveGamepadFamily == Family &&
        player.Bindings.Revision == _bindings && player.State.LayoutRevision == _layout &&
        Settings.Symbols == Symbols) { return; }

    foreach (var image in Settings.Symbols.Images) atlas.Verify(image);

    (_player, Device, Family, Symbols) = (player, player.Device, player.EffectiveGamepadFamily, Settings.Symbols);
    (_bindings, _layout) = (player.Bindings.Revision, player.State.LayoutRevision);
    Version++;
  }

  /// <summary>Returns whether there is already a player.</summary>
  internal bool TryGetPlayer([NotNullWhen(true)] out PlayerInput? player) {
    player = _player;
    return player is not null;
  }
}
