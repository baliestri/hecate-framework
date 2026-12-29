// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;

namespace Prototype.Interface;

/// <summary>Rows that the player adds, removes, and puts in another order.</summary>
public sealed class ShapeList {
  private const int START = 24;
  private readonly SignalList<ShapeItem> _items = [];
  private readonly Random _random;
  private int _lastNumber;

  /// <summary>Creates a list that already has rows.</summary>
  /// <param name="random">Chooses the shapes and the order.</param>
  public ShapeList(Random random) {
    _random = random;
    for (var row = 0; row < START; row++) Add();
  }

  /// <summary>Rows, from top to bottom. Reading them inside a binding follows their changes.</summary>
  public IReadOnlyList<ShapeItem> Items => _items;

  /// <summary>Adds a row at the top, with a number that was never used.</summary>
  public void Add()
    => _items.Insert(0, new ShapeItem(++_lastNumber, _random.GetItems(Enum.GetValues<Shape>(), 1)[0]));

  /// <summary>Takes a row away.</summary>
  public void Remove(ShapeItem item)
    => _items.Remove(item);

  /// <summary>Moves a row to the top.</summary>
  public void Raise(ShapeItem item) {
    if (_items.Remove(item)) { _items.Insert(0, item); }
  }

  /// <summary>Puts the same rows in another order.</summary>
  public void Shuffle() {
    var items = _items.ToArray();
    _random.Shuffle(items);
    _items.Clear();
    foreach (var item in items) _items.Add(item);
  }
}
