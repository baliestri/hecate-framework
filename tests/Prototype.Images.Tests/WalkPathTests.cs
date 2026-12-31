// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Prototype.Images.Tests;

public sealed class WalkPathTests {
  private readonly static WalkPath _path = new(6, 4);

  [Theory]
  [InlineData(0, -3, -2, 0, 1)]
  [InlineData(5, -2, 2, 1, 0)]
  [InlineData(11, 3, 1, 0, -1)]
  [InlineData(15, 2, -2, -1, 0)]
  [InlineData(41, -3, -1, 0, 1)]
  public void FollowsEachSide(float meters, float x, float z, float directionX, float directionZ)
    => Assert.Equal((new Vector3(x, 0, z), new Vector3(directionX, 0, directionZ)), _path.Follow(meters));

  [Fact]
  public void NeverJumps() {
    for (var meters = 0f; meters < _path.Length * 2; meters += 0.1f)
      Assert.True(Vector3.Distance(_path.Follow(meters).Place, _path.Follow(meters + 0.1f).Place) < 0.101f);
  }
}
