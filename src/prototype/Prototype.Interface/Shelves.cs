// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;

namespace Prototype.Interface;

/// <summary>Two shelves with places for pieces. The second one starts where the first one ends.</summary>
public sealed class Shelves {
  /// <summary>Places in each shelf.</summary>
  public const int COLUMNS = 4;

  /// <summary>Places in both shelves.</summary>
  public const int SIZE = COLUMNS * 2;

  private readonly Signal<Shape?>[] _slots = [
    .. Enumerable.Range(0, SIZE).Select(slot => new Signal<Shape?>(Enum.IsDefined((Shape)slot) ? (Shape)slot : null))
  ];

  /// <summary>Returns what is in a place, or null. Reading it inside a binding follows its changes.</summary>
  public Shape? this[int slot] => _slots[slot].Value;

  /// <summary>Exchanges what is in two places. One of them may be empty.</summary>
  public void Swap(int first, int second)
    => (_slots[first].Value, _slots[second].Value) = (_slots[second].Value, _slots[first].Value);

  /// <summary>Moves a piece to the first free place of the other shelf, when there is one.</summary>
  public void Send(int slot) {
    if (this[slot] is null) { return; }

    var start = slot < COLUMNS ? COLUMNS : 0;
    for (var target = start; target < start + COLUMNS; target++)
      if (this[target] is null) {
        Swap(slot, target);
        return;
      }
  }
}
