// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Numerics;
using Sylphie.Core;
using Sylphie.UI;
using static Sylphie.Tests.UI.TestScreen;

namespace Sylphie.Tests.UI;

public sealed class StructureTests {
  private int _composed;

  [Fact]
  public void WhenAddsAndRemovesItsContentInTheSamePlace() {
    var isOpen = new Signal<bool>(false);
    var screen = new TestScreen(() => Compose.Column(10, Box(10, 10),
      Compose.When(() => isOpen.Value, () => Box(20, 20)),
      Box(30, 30)));
    Assert.Equal([new RectangleF(0, 0, 10, 10), new RectangleF(0, 20, 30, 30)], screen.GetAreas());
    isOpen.Value = true;
    Assert.Equal([new RectangleF(0, 0, 10, 10), new RectangleF(0, 20, 20, 20), new RectangleF(0, 50, 30, 30)],
      screen.GetAreas());
    isOpen.Value = false;
    Assert.Equal(2, screen.Draw().Count);
  }

  [Fact]
  public void ContentIsRemovedBeforeItsBindingsReadWhatNoLongerExists() {
    var name = new Signal<string?>("abc");
    var screen = new TestScreen(() => Compose.When(() => name.Value is not null,
      () => Compose.Text(Bind.OneWay(() => name.Value!.Trim()))));
    Assert.Equal(3, screen.Draw().Count);
    name.Value = null;
    Assert.Empty(screen.Draw());
    Assert.Equal(1, name.WatcherCount);
  }

  [Fact]
  public void ForEachComposesOnlyNewItems() {
    var sizes = new SignalList<int> { 10, 20 };
    var screen = OpenList(sizes);
    Assert.Equal([10, 20], GetWidths(screen));
    sizes.Insert(0, 30);
    Assert.Equal([30, 10, 20], GetWidths(screen));
    sizes.Remove(10);
    Assert.Equal([30, 20], GetWidths(screen));
    Assert.Equal(3, _composed);
  }

  [Fact]
  public void ForEachMovesElementsWithoutComposingAgain() {
    var sizes = new Signal<int[]>([10, 20, 30]);
    var screen = new TestScreen(() => Compose.Column(Compose.ForEach(() => sizes.Value, size => size, Create)));
    screen.Draw();
    sizes.Value = [30, 10, 20];
    Assert.Equal([30, 10, 20], GetWidths(screen));
    Assert.Equal(3, _composed);
  }

  [Fact]
  public void AnotherItemWithTheSameKeyComposesAgain() {
    var items = new SignalList<(int Id, int Size)> { (1, 10), (2, 20) };
    var screen = new TestScreen(() => Compose.Column(Compose.ForEach(() => items, item => item.Id,
      item => Create(item.Size))));
    screen.Draw();
    items[0] = (1, 15);
    Assert.Equal([15, 20], GetWidths(screen));
    Assert.Equal(3, _composed);
  }

  [Fact]
  public void RepeatedKeysAreAnError() {
    var sizes = new SignalList<int> { 10 };
    var screen = OpenList(sizes);
    sizes.Add(10);
    Assert.Contains("10", Assert.Throws<InvalidOperationException>(screen.Draw).Message, StringComparison.Ordinal);
  }

  [Fact]
  public void GroupsHaveNoPlaceOfTheirOwn() {
    var sizes = new SignalList<int> { 10, 20, 30 };
    var screen = new TestScreen(() => Compose.Grid(2, 0, Compose.When(true, () => Compose.ForEach(() => sizes,
      size => size, Create)), Box(40, 40)).Align(Alignment.TopLeft));
    Assert.Equal([new PointF(0, 0), new PointF(40, 0), new PointF(0, 10), new PointF(40, 10)],
      screen.GetAreas().Select(area => area.Location));
    Assert.Throws<InvalidOperationException>(() => Compose.When(true, () => Box(1, 1)).Width(10));
  }

  [Theory]
  [InlineData(500, 300, 450, 280)]
  [InlineData(10, 10, 0, 0)]
  [InlineData(5000, 5000, 1820, 1060)]
  public void AtStaysOverThePointAndInsideTheWindow(float x, float y, float left, float top)
    => Assert.Equal([new RectangleF(left, top, 100, 20)],
      new TestScreen(() => Compose.At(new Vector2(x, y), Box(100, 20))).GetAreas());

  [Fact]
  [SuppressMessage("ReSharper", "AccessToModifiedClosure",
    Justification = "The screen reads the variable again, which is what the test shows.")]
  public void AtFollowsThePointAndHidesWithoutOne() {
    Vector2? point = new Vector2(500, 300);
    var screen = new TestScreen(() => Compose.Stack(Compose.At(Bind.EachFrame(() => point), Box(100, 20)), Box(1, 1)));
    Assert.Equal(new PointF(450, 280), screen.GetAreas()[0].Location);
    point = new Vector2(501, 310);
    Assert.Equal(new PointF(451, 290), screen.GetAreas()[0].Location);
    point = null;
    Assert.Single(screen.Draw());
    point = new Vector2(600, 300);
    Assert.Equal(new PointF(550, 280), screen.GetAreas()[0].Location);
  }

  private TestScreen OpenList(SignalList<int> sizes)
    => new(() => Compose.Column(Compose.ForEach(() => sizes, size => size, Create)));

  private Element Create(int size) {
    _composed++;
    return Box(size, 10);
  }

  private static IEnumerable<int> GetWidths(TestScreen screen)
    => screen.GetAreas().Select(area => (int)area.Width);
}
