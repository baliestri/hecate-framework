// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Interface.Tests;

public sealed class ShapeListTests {
  private readonly ShapeList _list = new(new Random(1));

  [Fact]
  public void StartsWithMoreRowsThanFitAndDifferentNumbers() {
    Assert.True(_list.Items.Count >= 20);
    Assert.Equal(_list.Items.Count, _list.Items.Select(item => item.Number).Distinct().Count());
  }

  [Fact]
  public void AddsAtTheTopWithANewNumber() {
    var before = _list.Items.ToArray();
    _list.Add();
    Assert.Equal(before, _list.Items.Skip(1));
    Assert.DoesNotContain(_list.Items[0].Number, before.Select(item => item.Number));
  }

  [Fact]
  public void ANumberIsNotUsedAgain() {
    _list.Add();
    var removed = _list.Items[0];
    _list.Remove(removed);
    Assert.DoesNotContain(removed, _list.Items);
    _list.Add();
    Assert.NotEqual(removed.Number, _list.Items[0].Number);
  }

  [Fact]
  public void RaisesARowAndKeepsTheOthersInOrder() {
    var before = _list.Items.ToArray();
    _list.Raise(before[3]);
    Assert.Equal([before[3], .. before[..3], .. before[4..]], _list.Items);
  }

  [Fact]
  public void ShufflesTheSameRows() {
    var before = _list.Items.ToArray();
    _list.Shuffle();
    Assert.NotEqual(before, _list.Items);
    Assert.Equal(before.OrderBy(item => item.Number), _list.Items.OrderBy(item => item.Number));
    Assert.NotEmpty(before);
  }
}
