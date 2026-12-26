// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;

namespace Sylphie.Tests.Core;

public sealed class LinearColorTests {
  [Fact]
  public void ReadsChannelsAndRemovesTheCurve() {
    Assert.Equal(Vector4.One, LinearColor.FromRgb(0xFFFFFF));
    var color = LinearColor.FromRgb(0xFF8000);
    Assert.Equal(1, color.X);
    Assert.Equal(0.2159f, color.Y, 4);
    Assert.Equal(0, color.Z);
  }
}
