// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.Input;

/// <summary>Input of one frame. The platform writes it; everything else only reads.</summary>
public sealed class InputState {
  private readonly HashSet<Key> _down = [];
  private readonly HashSet<Key> _pressed = [];

  public Vector2 Pointer { get; private set; }
  public float Wheel { get; private set; }

  public bool IsDown(Key key)
    => _down.Contains(key);

  public bool WasPressed(Key key)
    => _pressed.Contains(key);

  /// <summary>Clears what belongs to a single frame. Call before reading platform events.</summary>
  public void BeginFrame() {
    _pressed.Clear();
    Wheel = 0;
  }

  public void SetKey(Key key, bool isDown) {
    if (!isDown) {
      _down.Remove(key);
      return;
    }

    if (_down.Add(key)) { _pressed.Add(key); }
  }

  public void MovePointer(Vector2 position)
    => Pointer = position;

  public void AddWheel(float steps)
    => Wheel += steps;

  /// <summary>Releases every key. Call when the window loses focus.</summary>
  public void ReleaseAll()
    => _down.Clear();
}
