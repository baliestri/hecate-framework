// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Network.Tests;

public sealed class CounterTests {
  private readonly Counter _counter = new();

  [Fact]
  public void AddsAndTakes() {
    Assert.Equal(Counter.START, _counter.Value);
    Assert.True(_counter.Add(5));
    Assert.True(_counter.Add(-7));
    Assert.Equal(Counter.START - 2, _counter.Value);
  }

  [Theory]
  [InlineData(Counter.MAXIMUM + 1, Counter.MAXIMUM)]
  [InlineData(-Counter.MAXIMUM, 0)]
  public void StopsAtItsLimits(int amount, int expected) {
    Assert.True(_counter.Add(amount));
    Assert.Equal(expected, _counter.Value);
    Assert.False(_counter.Add(amount));
    Assert.Equal(expected, _counter.Value);
  }
}
