// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class BillboardDataTests {
  private readonly static Vector3 _ambient = new(0.5f, 0.25f, 0.125f);

  [Fact]
  public void KeepsThePlaceAndTheShape() {
    var billboard = new Billboard(new Vector3(1, 2, 3), new Vector2(4, 5), Vector4.One) {
      Rotation = 6, Pivot = new Vector2(0.5f, 0), Source = new RectangleF(0.1f, 0.2f, 0.3f, 0.4f)
    };
    var data = BillboardData.Create(billboard, _ambient);
    Assert.Equal(new Vector4(1, 2, 3, 6), data.Place);
    Assert.Equal(new Vector4(4, 5, 0.5f, 0), data.Shape);
    Assert.Equal(new Vector4(0.1f, 0.2f, 0.3f, 0.4f), data.Source);
  }

  [Fact]
  public void StartsWithTheWholeImageAroundTheCenter() {
    var data = BillboardData.Create(new Billboard(default, Vector2.One, Vector4.One), _ambient);
    Assert.Equal(new Vector4(1, 1, 0.5f, 0.5f), data.Shape);
    Assert.Equal(new Vector4(0, 0, 1, 1), data.Source);
  }

  [Theory]
  [InlineData(BillboardLighting.Unlit, 0, 1, 1, 1)]
  [InlineData(BillboardLighting.Unlit, 3, 4, 4, 4)]
  [InlineData(BillboardLighting.Ambient, 0, 0.5f, 0.25f, 0.125f)]
  [InlineData(BillboardLighting.Ambient, 2, 2.5f, 2.25f, 2.125f)]
  public void EmissionIsAddedToTheLight(BillboardLighting lighting, float emission, float red, float green,
    float blue) {
    var data = BillboardData.Create(Colored(1) with { Lighting = lighting, Emission = emission }, _ambient);
    // The color is (1, 0.5, 0.25).
    Assert.Equal(new Vector4(red, green / 2, blue / 4, 1), data.Color);
  }

  [Fact]
  public void MultipliesTheColorByTheOpacityOnce()
    => Assert.Equal(new Vector4(0.5f, 0.25f, 0.125f, 0.5f), BillboardData.Create(Colored(0.5f), _ambient).Color);

  [Fact]
  public void AddsWithoutCoveringWhatIsBehind()
    => Assert.Equal(new Vector4(0.5f, 0.25f, 0.125f, 0),
      BillboardData.Create(Colored(0.5f) with { IsAdditive = true }, _ambient).Color);

  [Theory]
  [InlineData(1.5f)]
  [InlineData(float.PositiveInfinity)]
  public void AnOpacityAboveOneIsOne(float opacity)
    => Assert.Equal(new Vector4(1, 0.5f, 0.25f, 1), BillboardData.Create(Colored(opacity), _ambient).Color);

  [Fact]
  public void AmbientIsTheAverageOfTheTwoColors() {
    var frame = new RenderFrame { AmbientSky = new Vector3(1, 0.5f, 0), AmbientGround = new Vector3(0, 0.5f, 0.5f) };
    Assert.Equal(new Vector3(0.5f, 0.5f, 0.25f), BillboardData.GetAmbient(frame));
  }

  private static Billboard Colored(float opacity)
    => new(default, Vector2.One, new Vector4(1, 0.5f, 0.25f, opacity));
}
