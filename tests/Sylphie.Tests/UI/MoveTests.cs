// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class MoveTests {
  private readonly List<int> _clicks = [];
  private readonly SignalList<int> _items = new() { 0, 1, 2 };
  private readonly TestStack _stack = new();

  [Fact]
  public void ANewOrderSlidesTheElements() {
    _stack.Open(() => CreateList());
    Assert.Equal([0, 40, 80], GetPlaces());
    MoveFirstToEnd();
    Assert.Equal([0, 40, 80], GetPlaces());
    Assert.Equal([40, 20, 60], GetPlaces(0.5f));
    Assert.Equal([80, 0, 40], GetPlaces(0.5f));
  }

  [Fact]
  public void ANewPlaceStartsFromWhatIsOnTheScreen() {
    _stack.Open(() => CreateList());
    MoveFirstToEnd();
    GetPlaces();
    GetPlaces(0.5f);
    MoveFirstToEnd();
    Assert.Equal([40, 20, 60], GetPlaces());
    // The new order is 2, 0, 1.
    Assert.Equal([40, 50, 30], GetPlaces(0.5f));
    Assert.Equal([40, 80, 0], GetPlaces(0.5f));
  }

  [Fact]
  public void WhatAppearsIsAlreadyInItsPlace() {
    _stack.Open(() => CreateList());
    _items.Insert(0, 3);
    Assert.Equal([0, 40, 80, 0], GetPlaces());
    Assert.Equal([40, 80, 120, 0], GetPlaces(1));
  }

  [Fact]
  public void OnlyThePlaceInsideTheOuterElementCounts() {
    var point = new Vector2(100, 200);
    _stack.Open(() => Compose.At(Bind.EachFrame<Vector2?>(() => point), CreateList()));
    var before = GetPlaces();
    point.Y += 100;
    Assert.Equal(before.Select(place => place + 100), GetPlaces());
  }

  [Fact]
  public void AScrollDoesNotCount() {
    _stack.Open(() => Compose.Scroll(CreateList().Move(Motion.Smooth(1))).Height(100));
    _stack.MovePointer(50, 50);
    _stack.Frame(() => _stack.Input.AddWheel(-1));
    Assert.Equal([-20, 20, 60], GetPlaces());
  }

  [Fact]
  public void ANewSizeOfTheWindowDoesNotCount() {
    _stack.Open(() => CreateList().Align(Alignment.BottomRight));
    _stack.Resize(960, 540);
    Assert.Equal([480, 500, 520], GetPlaces());
  }

  [Fact]
  public void ThePointerUsesTheFinalPlace() {
    _stack.Open(() => CreateList());
    MoveFirstToEnd();
    _stack.Frame();
    _stack.Click(50, 10);
    Assert.Equal([1], _clicks);
  }

  [Fact]
  public void WithoutAnimationTheElementsGoAtOnce() {
    _stack.Open(() => CreateList());
    MoveFirstToEnd();
    _stack.Frame();
    _stack.Screens.IsAnimated = false;
    Assert.Equal([80, 0, 40], GetPlaces());
    MoveFirstToEnd();
    Assert.Equal([40, 80, 0], GetPlaces());
  }

  [Fact]
  public void SlidingCreatesNoGarbage() {
    _stack.Open(() => CreateList(100));
    MoveFirstToEnd();
    _stack.Frame();
    // Other threads of the suite may disturb a round, but not all of them.
    var least = Enumerable.Range(0, 10).Min(_ =>
    {
      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var frame = 0; frame < 50; frame++) _stack.Draw(0.01f);

      return GC.GetAllocatedBytesForCurrentThread() - before;
    });
    Assert.Equal(0, least);
  }

  private void MoveFirstToEnd() {
    var first = _items[0];
    _items.RemoveAt(0);
    _items.Add(first);
  }

  /// <summary>Runs a frame and returns the top of each item, in the order of their numbers.</summary>
  private float[] GetPlaces(float seconds = 0)
    => [.. _stack.Frame(seconds: seconds).OrderBy(quad => quad.Color.Z).Select(quad => quad.Area.Y)];

  private Element CreateList(float seconds = 1)
    => Compose.Column(Compose.ForEach(() => _items, item => item, item => Compose.Button(Compose.Stack(),
        () => _clicks.Add(item)).Width(100).Height(40).Style(new Style { Background = Fill.Color((uint)item) })
      .Move(Motion.Smooth(seconds)))).Align(Alignment.TopLeft);
}
