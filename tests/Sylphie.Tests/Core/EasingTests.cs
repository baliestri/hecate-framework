// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;

namespace Sylphie.Tests.Core;

public sealed class EasingTests {
  [Theory]
  [InlineData(-1, 0)]
  [InlineData(0.5f, 0.5f)]
  [InlineData(3, 1)]
  public void SmoothStepClampsAndCenters(float value, float expected)
    => Assert.Equal(expected, Easing.SmoothStep(0, 1, value), 5);

  [Fact]
  public void OvershootPassesTheEndAndComesBack() {
    Assert.Equal([0, 0, 1, 1], new[] { -1, 0, 1, 2 }.Select(value => Easing.Overshoot(value)));
    Assert.Equal(1.2f, Enumerable.Range(0, 101).Max(step => Easing.Overshoot(step / 100f)), 2);
  }

  [Fact]
  public void DampDoesNotDependOnFrameRate() {
    var single = Easing.Damp(0, 10, 5, 0.2f);
    var split = Easing.Damp(Easing.Damp(0, 10, 5, 0.1f), 10, 5, 0.1f);
    Assert.Equal(single, split, 4);
  }
}
