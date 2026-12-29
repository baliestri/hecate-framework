// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Collections;

namespace Sylphie.Core;

/// <summary>List that tells who reads it when it changes. Reading any part of it counts as reading all of it.</summary>
/// <typeparam name="T">Type of the items. Changes inside an item are not noticed.</typeparam>
public sealed class SignalList<T> : SignalSource, IReadOnlyList<T> {
  private readonly List<T> _items = [];

  /// <summary>Gets an item, or replaces it.</summary>
  public T this[int index] {
    get
    {
      Track();
      return _items[index];
    }
    set
    {
      VerifyWrite();
      _items[index] = value;
      Notify();
    }
  }

  /// <inheritdoc />
  public int Count {
    get
    {
      Track();
      return _items.Count;
    }
  }

  /// <inheritdoc />
  public IEnumerator<T> GetEnumerator() {
    Track();
    return _items.GetEnumerator();
  }

  IEnumerator IEnumerable.GetEnumerator()
    => GetEnumerator();

  /// <summary>Adds an item to the end.</summary>
  public void Add(T item)
    => Insert(_items.Count, item);

  /// <summary>Adds an item before the one at an index.</summary>
  public void Insert(int index, T item) {
    VerifyWrite();
    _items.Insert(index, item);
    Notify();
  }

  /// <summary>Removes the first item that is equal to the given one, and returns whether there was one.</summary>
  public bool Remove(T item) {
    var index = _items.IndexOf(item);
    if (index < 0) { return false; }

    RemoveAt(index);
    return true;
  }

  /// <summary>Removes the item at an index.</summary>
  public void RemoveAt(int index) {
    VerifyWrite();
    _items.RemoveAt(index);
    Notify();
  }

  /// <summary>Removes every item.</summary>
  public void Clear() {
    VerifyWrite();
    if (_items.Count == 0) { return; }

    _items.Clear();
    Notify();
  }
}
