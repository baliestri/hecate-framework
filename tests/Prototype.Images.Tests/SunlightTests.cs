// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Prototype.Images.Tests;

public sealed class SunlightTests {
  [Theory]
  [InlineData(0, 0, 0, 0, 1)]
  [InlineData(90, 0, 1, 0, 0)]
  [InlineData(200, 90, 0, 1, 0)]
  public void TurnsDegreesIntoADirection(float direction, float height, float x, float y, float z)
    => Assert.True(Vector3.Distance(new Vector3(x, y, z), new Sunlight(direction, height).Vector) < 0.0001f);

  [Fact]
  public void GoesAroundButNotOverTheTopOrUnderTheGround() {
    var sun = new Sunlight(350, 80, true);
    Assert.Equal(new Sunlight(10, 90, true), sun.Move(20, 20));
    Assert.Equal(new Sunlight(330, Sunlight.MINIMUM_HEIGHT, true), sun.Move(-20, -200));
    Assert.Equal(new Sunlight(355, 80), new Sunlight(5, 80).Move(-10, 0));
  }
}
