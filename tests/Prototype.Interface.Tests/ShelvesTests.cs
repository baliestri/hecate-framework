// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Interface.Tests;

public sealed class ShelvesTests {
  private readonly Shelves _shelves = new();

  private Shape?[] Slots => [.. Enumerable.Range(0, Shelves.SIZE).Select(slot => _shelves[slot])];

  [Fact]
  public void StartsWithEveryShapeAndHasFreePlaces() {
    Assert.Equal(Enum.GetValues<Shape>(), Slots.OfType<Shape>());
    Assert.Contains(null, Slots);
  }

  [Fact]
  public void SwapsTwoPieces() {
    var before = Slots;
    Assert.NotEqual(before[0], before[1]);
    _shelves.Swap(0, 1);
    Assert.Equal([before[1], before[0], .. before[2..]], Slots);
  }

  [Fact]
  public void SendsAPieceToTheFirstFreePlaceOfTheOtherShelf() {
    var piece = _shelves[1];
    var free = Array.IndexOf(Slots, null);
    Assert.True(free >= Shelves.COLUMNS);
    _shelves.Send(1);
    Assert.Equal(piece, _shelves[free]);
    Assert.Null(_shelves[1]);
    _shelves.Send(free);
    Assert.Equal(piece, _shelves[1]);
  }

  [Fact]
  public void AFullShelfReceivesNothing() {
    _shelves.Send(0);
    _shelves.Send(1);
    var before = Slots;
    Assert.DoesNotContain(null, before[Shelves.COLUMNS..]);
    _shelves.Send(2);
    Assert.Equal(before, Slots);
  }

  [Fact]
  public void AnEmptyPlaceSendsNothing() {
    var before = Slots;
    Assert.Null(before[^1]);
    _shelves.Send(Shelves.SIZE - 1);
    Assert.Equal(before, Slots);
  }
}
