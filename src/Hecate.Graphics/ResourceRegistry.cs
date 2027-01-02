// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Graphics;

/// <summary>
///   Gives a number to each resource that a game sends to the renderer. The number of one that was removed never comes
///   back.
/// </summary>
/// <typeparam name="T">What is kept for each one.</typeparam>
/// <param name="kind">What the resources are, for the messages of the errors.</param>
/// <param name="next">Number of the first one.</param>
internal abstract class ResourceRegistry<T>(string kind, int next) {
  private readonly Dictionary<int, T> _items = [];
  private int _next = next;

  internal int Count => _items.Count;

  internal IReadOnlyCollection<T> Values => _items.Values;

  internal void Clear()
    => _items.Clear();

  protected bool HasItem(int number)
    => _items.ContainsKey(number);

  protected T Get(int number)
    => _items[number];

  /// <exception cref="OverflowException">There are no more numbers.</exception>
  protected int AddItem(T item) {
    var number = _next;
    _next = checked(_next + 1);
    _items.Add(number, item);
    return number;
  }

  /// <summary>Makes sure that adding this many items cannot fail.</summary>
  /// <exception cref="OverflowException">There are not enough numbers.</exception>
  protected void Reserve(int count) {
    _ = checked(_next + count);
    _items.EnsureCapacity(_items.Count + count);
  }

  /// <exception cref="ArgumentException">There is no such number.</exception>
  protected T RemoveItem(int number)
    => _items.Remove(number, out var removed)
      ? removed
      : throw new ArgumentException($"There is no {kind} {number}: it was removed or never existed.", nameof(number));

  /// <exception cref="ArgumentException">There is no such number.</exception>
  protected void VerifyItem(int number, string parameter) {
    if (!HasItem(number)) {
      throw new ArgumentException($"The frame uses {kind} {number}, which was removed or never existed.", parameter);
    }
  }
}
