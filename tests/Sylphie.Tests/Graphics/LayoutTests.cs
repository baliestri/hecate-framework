// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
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
    Assert.Equal(144, Unsafe.SizeOf<OverlayQuad>());
    Assert.Equal(64, Unsafe.SizeOf<OverlayCut>());
    Assert.Equal(192, Unsafe.SizeOf<PostUniforms>());
    Assert.Equal(80, Unsafe.SizeOf<AirUniforms>());
    Assert.Equal(352, Unsafe.SizeOf<AirLightUniforms>());
    Assert.Equal(16 + RenderFrame.MAXIMUM_AIR_PATCHES * 48, Unsafe.SizeOf<AirPatchUniforms>());
  }

  [Fact]
  public void TheValuesOfARectangleAreInTheOrderOfTheShader() {
    OverlayQuad[] quads = [
      new(new RectangleF(0, 1, 2, 3), new RectangleF(4, 5, 6, 7), new Vector4(8, 9, 10, 11),
        new RectangleF(12, 13, 14, 15),
        new Vector4(16, 17, 18, 19)) {
        EndColor = new Vector4(20, 21, 22, 23), Offset = new Vector2(24, 25), Blur = 26, Spread = 27,
        Direction = new Vector2(28, 29), Thickness = 30, Hollow = 31, Range = 32, Lean = 33, Cut = 34
      }
    ];
    Assert.Equal(Enumerable.Range(0, 35).Select(value => (float)value),
      MemoryMarshal.Cast<OverlayQuad, float>(quads.AsSpan()).ToArray().Take(35));
  }

  [Fact]
  public void TheValuesOfACutAreInTheOrderOfTheShader() {
    OverlayCut[] cuts = [
      new() {
        Area = new RectangleF(0, 1, 2, 3), Radii = new Vector4(4, 5, 6, 7), Center = new Vector2(8, 9), Amount = 10,
        AreaSlant = 11, Slant = 12, Saturation = 13
      }
    ];
    Assert.Equal(Enumerable.Range(0, 14).Select(value => (float)value),
      MemoryMarshal.Cast<OverlayCut, float>(cuts.AsSpan()).ToArray().Take(14));
  }
}
