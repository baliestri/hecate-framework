// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Numerics;
using Sylphie.Core;
using Sylphie.UI;
using static Sylphie.Tests.UI.TestScreen;

namespace Sylphie.Tests.UI;

public sealed class ScreenTests {
  [Fact]
  public void ComposesOnceAndReadsOnlyWhatChanged() {
    var (composed, read) = (0, 0);
    var name = new Signal<string>("a");
    var other = new Signal<string>("a");
    var screen = new TestScreen(() =>
    {
      composed++;
      return Compose.Column(Compose.Text(Bind.OneWay(name)), Compose.Text(Bind.OneWay(() =>
      {
        read++;
        return other.Value;
      })));
    });
    screen.Draw();
    name.Value = "abc";
    Assert.Equal(4, screen.Draw().Count);
    screen.Draw();
    Assert.Equal((1, 1), (composed, read));
  }

  [Fact]
  public void ChangesWaitForTheNextUpdate() {
    var name = new Signal<string>("a");
    var reads = new List<string>();
    var screen = new TestScreen(() => Compose.Text(Bind.OneWay(() =>
    {
      reads.Add(name.Value);
      return name.Value;
    })));
    name.Value = "b";
    name.Value = "c";
    Assert.Equal(["a"], reads);
    screen.Draw();
    Assert.Equal(["a", "c"], reads);
  }

  [Fact]
  [SuppressMessage("ReSharper", "AccessToModifiedClosure",
    Justification = "The screen reads the variable again, which is what the test shows.")]
  public void EachFrameFollowsStateWithoutSignals() {
    var name = "a";
    var screen = new TestScreen(() => Compose.Text(Bind.EachFrame(() => name)));
    Assert.Single(screen.Draw());
    name = "abc";
    Assert.Equal(3, screen.Draw().Count);
  }

  [Fact]
  public void OneWayWithoutSignalsSuggestsWhatToUse() {
    var error = Assert.Throws<InvalidOperationException>(() =>
      new TestScreen(() => Compose.Column(Compose.Text("a"), Compose.Text(Bind.OneWay(() => "a")))));
    Assert.Contains("Bind.EachFrame", error.Message, StringComparison.Ordinal);
  }

  [Fact]
  public void AnElementHasOnePlace() {
    var text = Compose.Text("a");
    Assert.Throws<InvalidOperationException>(() => new TestScreen(() => Compose.Column(text, text)));
    // The failure released it.
    var screen = new TestScreen(() => text);
    Assert.Throws<InvalidOperationException>(() => new TestScreen(() => Compose.Column(text)));
    Assert.Single(screen.Draw());
  }

  [Fact]
  public void AnOpenElementCannotBeEdited() {
    var text = Compose.Text("a");
    _ = new TestScreen(() => text);
    Assert.Throws<InvalidOperationException>(() => text.Width(10));
    Assert.Throws<InvalidOperationException>(() => text.Style(new Style()));
  }

  [Fact]
  public void NullChildrenAreIgnored()
    => Assert.Single(new TestScreen(() => Compose.Column(null, Box(10, 10), null)).Draw());

  [Fact]
  public void ClosingStopsFollowingAndAllowsOpeningAgain() {
    var name = new Signal<string>("a");
    var screen = new TestScreen(() => Compose.Text(Bind.OneWay(name)));
    Assert.Equal(1, name.WatcherCount);
    screen.Screen.Close();
    Assert.Equal(0, name.WatcherCount);
    Assert.Throws<InvalidOperationException>(screen.Draw);
    name.Value = "ab";
    screen.Screen.Open(screen.Atlas);
    Assert.Equal(2, screen.Draw().Count);
  }

  [Fact]
  public void RebuildKeepsThePreviousElementsAfterAnError() {
    var name = new Signal<string>("ab");
    var screen = new TestScreen(() => Compose.Text(Bind.OneWay(name)));
    Assert.Throws<InvalidOperationException>(() => screen.Screen.Rebuild(() => Compose.Text(Bind.OneWay(() => ""))));
    Assert.Equal(2, screen.Draw().Count);
    screen.Screen.Rebuild(() => Box(10, 10));
    Assert.Equal([new RectangleF(0, 0, 10, 10)], screen.GetAreas());
    Assert.Equal(0, name.WatcherCount);
  }

  [Fact]
  public void AnErrorInABindingDoesNotLoseTheOthers() {
    var name = new Signal<string>("a");
    var screen = new TestScreen(() => Compose.Column(
      Compose.Text(Bind.OneWay(() => name.Value.Length > 1 ? throw new FormatException() : name.Value)),
      Compose.Text(Bind.OneWay(name))));
    name.Value = "abc";
    Assert.Throws<FormatException>(screen.Draw);
    Assert.Equal(4, screen.Draw().Count);
    name.Value = "b";
    Assert.Equal(2, screen.Draw().Count);
  }

  [Fact]
  [SuppressMessage("ReSharper", "AccessToModifiedClosure",
    Justification = "The screen reads the variable again, which is what the test shows.")]
  public void AStillScreenCreatesNoGarbage() {
    var frame = 0;
    var health = new Signal<int>(10);
    var screen = new TestScreen(() => Compose.Column(4, Compose.Text(Bind.OneWay(() => $"{health.Value}")),
      Compose.Row(Compose.Text("a b c"), Compose.Spacer(), Box(10, 10)),
      Compose.Grid(3, 5, Box(10, 10), Box(20, 20)).Width(300),
      Compose.At(Bind.EachFrame<Vector2?>(() => new Vector2(frame, 100)), Compose.Text("a"))));
    var least = long.MaxValue;
    // The runtime itself allocates once in a while. Garbage of the screen would appear in every round.
    for (var round = 0; round < 10; round++) {
      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var end = frame + 50; frame < end; frame++) screen.Draw();

      least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    Assert.Equal(0, least);
  }
}
