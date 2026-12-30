// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class ColorTableRegistryTests {
  private readonly RenderFrame _frame = new();
  private readonly ColorTableRegistry<string> _registry = new();

  [Fact]
  public void ANumberNeverComesBack() {
    var first = _registry.Add("first");
    Assert.Equal("first", _registry[first]);
    Assert.Equal("first", _registry.Remove(first));
    Assert.NotEqual(first, _registry.Add("second"));
    var error = Assert.Throws<ArgumentException>(() => _registry.Remove(first));
    Assert.Contains("color table 1:", error.Message, StringComparison.Ordinal);
  }

  /// <summary>A lookup that forgot its table does not use the first one that was added.</summary>
  [Fact]
  public void TheDefaultNumberIsOfNoTable() {
    _registry.Add("first");
    _frame.ColorLookup = new ColorLookup(default);
    Refuse(0);
  }

  [Fact]
  public void RefusesATableThatWasRemoved() {
    var (first, second) = (_registry.Add("first"), _registry.Add("second"));
    _frame.ColorLookup = new ColorLookup(first) { Next = second, Blend = 0.5f };
    _registry.Verify(_frame);
    _registry.Remove(second);
    Refuse(second.Index);
    _registry.Remove(first);
    Refuse(first.Index);
  }

  /// <summary>A game can remove a table as soon as a change of colors ends.</summary>
  [Fact]
  public void OnlyLooksAtTheTablesThatAreSeen() {
    var (kept, removed) = (_registry.Add("kept"), _registry.Add("removed"));
    _registry.Remove(removed);
    foreach (var lookup in new[] {
               new ColorLookup(removed, 0) { Next = removed, Blend = 0.5f }, new ColorLookup(kept) { Next = removed },
               new ColorLookup(removed) { Next = kept, Blend = 1 }
             }) {
      _frame.ColorLookup = lookup;
      _registry.Verify(_frame);
    }

    _frame.ColorLookup = new ColorLookup(kept) { Next = removed, Blend = 1 };
    Refuse(removed.Index);
  }

  private void Refuse(int number) {
    var error = Assert.Throws<ArgumentException>(() => _registry.Verify(_frame));
    Assert.Contains($"color table {number},", error.Message, StringComparison.Ordinal);
  }
}
