// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.Input;

/// <summary>Input of one frame. The platform writes it; everything else only reads.</summary>
public sealed class InputState {
  private readonly HashSet<PointerButton> _clicked = [];
  private readonly HashSet<Key> _down = [];
  private readonly HashSet<Key> _pressed = [];
  private readonly HashSet<Key> _typed = [];

  /// <summary>Pointer position, from (0, 0) at the top left of the window to (1, 1) at the bottom right.</summary>
  public Vector2 Pointer { get; private set; }

  public float Wheel { get; private set; }

  /// <summary>Text typed in this frame, while the platform has text input enabled.</summary>
  public string Text { get; private set; } = "";

  public bool IsDown(Key key)
    => _down.Contains(key);

  public bool WasPressed(Key key)
    => _pressed.Contains(key);

  /// <summary>Like <see cref="WasPressed" />, but also true each time a key that is being held repeats.</summary>
  public bool WasTyped(Key key)
    => _typed.Contains(key);

  public bool WasClicked(PointerButton button)
    => _clicked.Contains(button);

  /// <summary>Clears what belongs to a single frame. Call before reading platform events.</summary>
  public void BeginFrame() {
    _pressed.Clear();
    _typed.Clear();
    _clicked.Clear();
    Wheel = 0;
    Text = "";
  }

  public void SetKey(Key key, bool isDown) {
    if (!isDown) {
      _down.Remove(key);
      return;
    }

    _typed.Add(key);
    if (_down.Add(key)) { _pressed.Add(key); }
  }

  public void MovePointer(Vector2 position)
    => Pointer = position;

  public void Click(PointerButton button)
    => _clicked.Add(button);

  public void AddText(string text)
    => Text += text;

  public void AddWheel(float steps)
    => Wheel += steps;

  /// <summary>Releases every key. Call when the window loses focus.</summary>
  public void ReleaseAll()
    => _down.Clear();
}
