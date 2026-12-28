// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;
using Sylphie.Input;
using Sylphie.UI;

namespace Prototype.Input;

/// <summary>Screen where the player changes the key and the button of each action.</summary>
/// <param name="screens">Screens of the showcase.</param>
/// <param name="player">Input of the player.</param>
/// <param name="onChange">Runs after each change.</param>
public sealed class BindingsList(ScreenStack screens, PlayerInput player, Action onChange) {
  private const float NAME_WIDTH = 160;
  private const float LABEL_WIDTH = 300;
  private const float RESET_WIDTH = 120;
  private const float FAMILY_WIDTH = 260;

  /// <summary>Changes with the bindings, which are not signals, so that the state of the buttons is read again.</summary>
  private readonly Signal<int> _version = new(0);

  private Screen? _list;
  private Screen? _prompt;
  private Screen? _waiting;

  /// <summary>Whether the screen is open.</summary>
  public bool IsOpen => _list is { IsOpen: true };

  /// <summary>Opens the screen, unless it is already open.</summary>
  public void Open() {
    if (!IsOpen) { _list = screens.Open(new Screen(ComposeList) { IsModal = true }); }
  }

  /// <summary>Follows the choice of a key. Call in each frame, after the update of the screens.</summary>
  public void Update() {
    if (_waiting is not null &&
        !player.IsCapturing) {
      screens.Close(_waiting);
      _waiting = null;
    }

    if (player.Captured is { } captured) { Give(captured.Action, [captured.Binding]); }
  }

  private Element ComposeList()
    => ComposeDialog(Compose.Text("Bindings").Style(ShowcaseTheme.Title),
      ComposeCells("Action", Compose.Text("Keyboard and mouse"), Compose.Text("Controller"))
        .Style(ShowcaseTheme.FixedRow),
      Compose.Column(8, PieceActions.Map.Actions.Select(ComposeAction)),
      Compose.Row(12, Compose.Button("Close", () => screens.Close(_list!)).Style(ShowcaseTheme.Button),
        Compose.Button("Reset all", ResetAll).Style(ShowcaseTheme.Button), Compose.Spacer(),
        Compose.Button(Follow(() => $"Symbols: {player.PreferredGamepadFamily?.ToString() ?? "Automatic"}"),
            ChangeFamily)
          .Style(ShowcaseTheme.Button).Width(FAMILY_WIDTH)),
      Compose.Row(24, Compose.InputHint("choose", InterfaceActions.Confirm),
        Compose.InputHint("close", InterfaceActions.Back)).Style(ShowcaseTheme.Caption));

  private Element ComposeAction(InputAction action) {
    var cells = ComposeCells(action.Name, Compose.InputBindings(action, InputDevice.KeyboardAndMouse),
      Compose.InputBindings(action, InputDevice.Gamepad));
    if (action is not ButtonAction button) { return cells.Style(ShowcaseTheme.FixedRow); }

    return Compose.Row(8, Compose.Button(cells, () => Capture(button)).Style(ShowcaseTheme.Button),
      Compose.Button("Reset", () => Give(button, [.. button.Defaults])).Style(ShowcaseTheme.Button).Width(RESET_WIDTH)
        .Enabled(Follow(() => !player.Bindings.Get(button).ToHashSet().SetEquals(button.Defaults))));
  }

  /// <summary>The stacks keep the columns in place when an action has nothing in one of the devices.</summary>
  private static Element ComposeCells(string name, Element keyboard, Element gamepad)
    => Compose.Row(12, Compose.Text(name).Width(NAME_WIDTH).Align(Alignment.Left),
      Compose.Stack(keyboard).Width(LABEL_WIDTH), Compose.Stack(gamepad).Width(LABEL_WIDTH));

  private static Element ComposeDialog(params IEnumerable<Element> content)
    => Compose.Stack(Compose.Column(16, content).Style(ShowcaseTheme.Dialog).Align(Alignment.Center))
      .Style(ShowcaseTheme.Veil);

  private Binding<T> Follow<T>(Func<T> read)
    => Bind.OneWay(() =>
    {
      _ = _version.Value;
      return read();
    });

  private void Capture(ButtonAction action) {
    player.StartCapture(action);
    _waiting = screens.Open(new Screen(() => ComposeDialog(Compose.Text($"Press a key or a button for {action.Name}"),
      Compose.Text("Escape or Start cancels").Style(ShowcaseTheme.Caption))) { IsModal = true });
  }

  /// <summary>Gives bindings to an action. What another action already uses needs an answer first.</summary>
  private void Give(ButtonAction action, ButtonBinding[] bindings) {
    var owners = bindings.Select(binding => player.Bindings.FindConflict(action, binding)).OfType<InputAction>()
      .Distinct().ToArray();
    // Bind takes a key only from another button, so a direction would keep it too.
    if (owners.FirstOrDefault(owner => owner is not ButtonAction) is { } fixedOwner) {
      Ask($"{fixedOwner.Name} uses it and cannot change", ("OK", null));
    }
    else if (owners.Length > 0) {
      Ask($"{string.Join(", ", owners.Select(owner => owner.Name))} uses it. Take it?", ("Take", Apply),
        ("Cancel", null));
    }
    else { Apply(); }

    void Apply() {
      player.Bindings.Bind(action, bindings);
      Refresh();
    }
  }

  /// <summary>Goes to the next family of symbols, and after the last one back to the one of the controller.</summary>
  private void ChangeFamily() {
    GamepadFamily?[] choices = [null, .. Enum.GetValues<GamepadFamily>()];
    player.PreferredGamepadFamily =
      choices[(Array.IndexOf(choices, player.PreferredGamepadFamily) + 1) % choices.Length];
    _version.Value++;
  }

  private void ResetAll() {
    player.Bindings.ResetAll();
    Refresh();
  }

  private void Refresh() {
    _version.Value++;
    onChange();
  }

  private void Ask(string question, params (string Text, Action? Run)[] answers)
    => _prompt = screens.Open(new Screen(() => ComposeDialog(Compose.Text(question),
      Compose.Row(12, answers.Select(answer => Compose.Button(answer.Text, () =>
      {
        screens.Close(_prompt!);
        answer.Run?.Invoke();
      }).Style(ShowcaseTheme.Button))))) { IsModal = true });
}
