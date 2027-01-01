// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Runtime.CompilerServices;
using Sylphie.Assets;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class LayoutTests {
  [Fact]
  public void SizesMatchTheShaders() {
    Assert.Equal(48, Unsafe.SizeOf<MeshVertex>());
    Assert.Equal(80, Unsafe.SizeOf<MeshInstance>());
    Assert.Equal(64, Unsafe.SizeOf<BillboardData>());
    Assert.Equal(128, Unsafe.SizeOf<CardData>());
    Assert.Equal(224, Unsafe.SizeOf<CameraUniforms>());
    Assert.Equal(32, Unsafe.SizeOf<LightData>());
    Assert.Equal(160, Unsafe.SizeOf<LightingUniforms>());
    Assert.Equal(320, Unsafe.SizeOf<LiquidUniforms>());
    Assert.Equal(72, Unsafe.SizeOf<OverlayQuad>());
    Assert.Equal(192, Unsafe.SizeOf<PostUniforms>());
    Assert.Equal(80, Unsafe.SizeOf<AirUniforms>());
    Assert.Equal(352, Unsafe.SizeOf<AirLightUniforms>());
  }
}
