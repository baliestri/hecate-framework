// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>Cards that hide what is behind them. The depth decides which one is seen, so they are grouped by image.</summary>
internal sealed class SolidCards {
  private const int NO_IMAGE = -1;
  private readonly List<(int Billboard, int Group)> _cards = [];
  private readonly Dictionary<int, int> _groups = [];
  private readonly List<int> _next = [];
  private readonly List<CardRange> _ranges = [];

  /// <summary>One range for each image, after <see cref="Close" />.</summary>
  internal ReadOnlySpan<CardRange> Ranges => CollectionsMarshal.AsSpan(_ranges);

  internal int Count => _cards.Count;

  /// <summary>Removes the cards and keeps their memory.</summary>
  internal void Clear() {
    _cards.Clear();
    _groups.Clear();
    _next.Clear();
    _ranges.Clear();
  }

  /// <param name="billboard">Place of the card in the frame.</param>
  /// <param name="image">Image that it shows.</param>
  internal void Add(int billboard, ImageId? image) {
    var key = image?.Index ?? NO_IMAGE;
    if (!_groups.TryGetValue(key, out var group)) {
      _groups.Add(key, group = _ranges.Count);
      _ranges.Add(new CardRange(image, 0, 0));
    }

    _ranges[group] = _ranges[group] with { Count = _ranges[group].Count + 1 };
    _cards.Add((billboard, group));
  }

  /// <summary>Gives a place to each range, after the last card.</summary>
  internal void Close() {
    var first = 0u;
    for (var group = 0; group < _ranges.Count; group++) {
      _ranges[group] = _ranges[group] with { First = first };
      first += _ranges[group].Count;
    }
  }

  /// <summary>Copies the cards to the places that the ranges say.</summary>
  internal void CopyTo(ReadOnlySpan<Billboard> billboards, in CardView view, Span<CardData> target) {
    _next.Clear();
    foreach (var range in _ranges) _next.Add((int)range.First);

    foreach (var (billboard, group) in _cards) target[_next[group]++] = CardData.Create(billboards[billboard], view);
  }
}
