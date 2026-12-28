// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;

namespace Sylphie.Tests.Core;

public sealed class FixedStepClockTests {
  [Fact]
  public void KeepsTheRemainderBetweenFrames() {
    var clock = new FixedStepClock(20);
    Assert.Equal(0, clock.Advance(0.03));
    Assert.Equal(1, clock.Advance(0.03));
    Assert.Equal(4, clock.Advance(0.2));
    Assert.Equal(5, clock.Tick);
    Assert.Equal(5.2, clock.Time, 9);
  }
}
