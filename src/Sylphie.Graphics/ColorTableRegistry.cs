// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Graphics;

/// <summary>Gives a number to each color table.</summary>
/// <typeparam name="T">What is kept for each table.</typeparam>
internal sealed class ColorTableRegistry<T>() : ResourceRegistry<T>("color table", 1) {
  internal T this[ColorTableId table] => Get(table.Index);

  /// <exception cref="OverflowException">There are no more numbers.</exception>
  internal ColorTableId Add(T table)
    => new(AddItem(table));

  /// <summary>Forgets a table, and returns what was kept for it.</summary>
  /// <exception cref="ArgumentException">There is no such table.</exception>
  internal T Remove(ColorTableId table)
    => RemoveItem(table.Index);

  /// <summary>Checks that the tables that are seen in a frame can be used.</summary>
  /// <exception cref="ArgumentException">One of them was removed, or never existed.</exception>
  internal void Verify(RenderFrame frame) {
    if (!frame.ColorLookup.IsEnabled) { return; }

    var (first, second) = frame.ColorLookup.GetSeen();
    VerifyItem(first.Index, nameof(frame));
    if (second is { } other) { VerifyItem(other.Index, nameof(frame)); }
  }
}
