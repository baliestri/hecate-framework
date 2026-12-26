// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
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

  /// <summary>Steps of the wheel in this frame, positive when it turns away from the player.</summary>
  public float Wheel { get; private set; }

  /// <summary>Text typed in this frame, while the platform has text input enabled.</summary>
  public string Text { get; private set; } = "";

  /// <summary>Whether a key is down now.</summary>
  public bool IsDown(Key key)
    => _down.Contains(key);

  /// <summary>Whether a key went down in this frame.</summary>
  public bool WasPressed(Key key)
    => _pressed.Contains(key);

  /// <summary>Like <see cref="WasPressed" />, but also true each time a key that is being held repeats.</summary>
  public bool WasTyped(Key key)
    => _typed.Contains(key);

  /// <summary>Whether a button of the pointer went down in this frame.</summary>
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

  /// <summary>Records that a key went down or up. Going down again without going up is a repetition.</summary>
  public void SetKey(Key key, bool isDown) {
    if (!isDown) {
      _down.Remove(key);
      return;
    }

    _typed.Add(key);
    if (_down.Add(key)) { _pressed.Add(key); }
  }

  /// <summary>Records the position of the pointer, in the units of <see cref="Pointer" />.</summary>
  public void MovePointer(Vector2 position)
    => Pointer = position;

  /// <summary>Records that a button of the pointer went down.</summary>
  public void Click(PointerButton button)
    => _clicked.Add(button);

  /// <summary>Records typed text, after the text already typed in this frame.</summary>
  public void AddText(string text)
    => Text += text;

  /// <summary>Records steps of the wheel.</summary>
  public void AddWheel(float steps)
    => Wheel += steps;

  /// <summary>Releases every key. Call when the window loses focus.</summary>
  public void ReleaseAll()
    => _down.Clear();
}
