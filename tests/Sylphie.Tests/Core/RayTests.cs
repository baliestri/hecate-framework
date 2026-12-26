// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;

namespace Sylphie.Tests.Core;

public sealed class RayTests {
  [Fact]
  public void HitsOnlyPlanesAhead() {
    var ray = new Ray(new Vector3(0, 2, 0), new Vector3(1, -1, 0));
    Assert.Equal(new Vector3(2, 0, 0), ray.HitPlane(0));
    Assert.Null(ray.HitPlane(3));
    Assert.Null(new Ray(Vector3.UnitY, Vector3.UnitX).HitPlane(0));
  }
}
