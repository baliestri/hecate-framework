// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Orders what is transparent, from the farthest to the closest. It does not know what the items are.</summary>
internal sealed class DepthOrder {
  private readonly static Comparison<DepthItem> _farthestFirst = (first, second) =>
  {
    var order = second.Distance.CompareTo(first.Distance);
    return order != 0 ? order : first.Index.CompareTo(second.Index);
  };

  private readonly List<DepthItem> _items = [];

  /// <summary>The items, in the order of the last <see cref="Sort" />.</summary>
  internal ReadOnlySpan<DepthItem> Items => CollectionsMarshal.AsSpan(_items);

  /// <summary>Removes the items and keeps their memory.</summary>
  internal void Clear()
    => _items.Clear();

  /// <summary>Adds an item, whose index is the number of items before it.</summary>
  /// <param name="distance">Distance from the camera, by the measure that suits the item.</param>
  internal void Add(float distance)
    => _items.Add(new DepthItem(distance, _items.Count));

  /// <summary>Orders the items. The ones at the same distance stay in the order in which they were added.</summary>
  internal void Sort()
    => _items.Sort(_farthestFirst);
}
