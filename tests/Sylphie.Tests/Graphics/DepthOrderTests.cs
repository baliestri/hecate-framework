// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class DepthOrderTests {
  private readonly DepthOrder _order = new();

  [Fact]
  public void GoesFromTheFarthestToTheClosest()
    => Assert.Equal([2, 0, 3, 1], Sort(5, -1, 9, 0));

  [Fact]
  public void KeepsTheOrderOfEqualDistances() {
    // Long enough for the sort to leave the method that would keep the order by itself.
    var distances = Enumerable.Range(0, 1000).Select(index => index % 3 == 0 ? 7f : 2f).ToArray();
    var expected = Enumerable.Range(0, 1000).OrderByDescending(index => distances[index]).ToArray();
    Assert.Equal(expected, Sort(distances));
  }

  [Fact]
  public void AcceptsDistancesThatAreNotNumbers()
    => Assert.Equal([1, 3, 0, 4, 2], Sort(1, float.PositiveInfinity, float.NaN, 5, float.NegativeInfinity));

  [Fact]
  public void StartsAgainAfterBeingCleared() {
    Sort(1, 2, 3);
    Assert.Equal([1, 0], Sort(4, 5));
  }

  [Fact]
  public void UsesNoMemoryAfterTheFirstTime() {
    Fill();
    Fill();
    var before = GC.GetAllocatedBytesForCurrentThread();
    Fill();
    Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

    void Fill() {
      _order.Clear();
      for (var index = 0; index < 10_000; index++) _order.Add(index * 7919 % 1000);

      _order.Sort();
    }
  }

  private int[] Sort(params ReadOnlySpan<float> distances) {
    _order.Clear();
    foreach (var distance in distances) _order.Add(distance);

    _order.Sort();
    return [.. _order.Items.ToArray().Select(item => item.Index)];
  }
}
