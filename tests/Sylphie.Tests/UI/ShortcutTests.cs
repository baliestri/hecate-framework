// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Input;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class ShortcutTests {
  private readonly static ActionMap _map = new("Game");
  private readonly static ButtonAction _remove = _map.Button("Remove", Key.Delete, GamepadButton.North);
  private readonly static Vector2 _size = new(1920, 1080);
  private readonly Atlas _atlas = new([TestScreen.Face], []);
  private readonly List<string> _events = [];
  private readonly InputState _input = new();
  private readonly PlayerInput _player;
  private readonly ScreenStack _screens;

  public ShortcutTests() {
    _atlas.Update(_size.Y, 0);
    _screens = new ScreenStack(_atlas);
    _player = new PlayerInput(_input, _map, InterfaceActions.Map);
    _player.Activate(_map);
    _input.MovePointer(Vector2.Zero, _size);
  }

  [Fact]
  public void ThePointerChoosesTheClosestElement() {
    Open(false);
    Frame(() => _input.MovePointer(new Vector2(150, 50), _size));
    Press(Key.Delete);
    Frame(() => _input.MovePointer(new Vector2(50, 50), _size));
    Press(Key.Delete);
    Frame(() => _input.MovePointer(new Vector2(900, 900), _size));
    Press(Key.Delete);
    Assert.Equal(["inside", "outside"], _events);
  }

  [Fact]
  public void TheFocusChoosesItToo() {
    _input.SetGamepad(true);
    Open(true);
    Frame(() => _input.SetButton(GamepadButton.DpadRight, true));
    Frame(() => _input.SetButton(GamepadButton.North, true));
    Assert.Equal(["inside"], _events);
  }

  [Fact]
  public void ADisabledElementAndAValueBeingDraggedDoNotRespond() {
    _screens.Open(new Screen(() => Compose.Row(CreateButton("disabled").Enabled(false),
      CreateButton("dragged").Drag(() => "a", _ => Compose.Stack())).Align(Alignment.TopLeft)));
    Frame(() => _input.MovePointer(new Vector2(50, 50), _size));
    Press(Key.Delete);
    Frame(() => _input.MovePointer(new Vector2(150, 50), _size));
    Frame(() => _input.SetButton(PointerButton.Left, true));
    Frame(() => _input.MovePointer(new Vector2(170, 50), _size));
    Press(Key.Delete);
    Assert.Empty(_events);
  }

  /// <summary>Opens a row that responds, with a button that does not and one that does.</summary>
  private void Open(bool isModal) {
    _screens.Open(new Screen(() => Compose.Row(Compose.Button(Compose.Stack(), () => { }).Width(100).Height(100),
      CreateButton("inside")).On(_remove, () => _events.Add("outside")).Align(Alignment.TopLeft)) {
      IsModal = isModal
    });
    Frame(() => { });
  }

  private Element CreateButton(string name)
    => Compose.Button(Compose.Stack(), () => { }).Width(100).Height(100).On(_remove, () => _events.Add(name));

  private void Press(Key key) {
    Frame(() => _input.SetKey(key, true));
    Frame(() => _input.SetKey(key, false));
  }

  private void Frame(Action input) {
    _input.BeginFrame();
    input();
    _player.Update(0);
    _screens.Update(_player, _size, 0);
  }
}
