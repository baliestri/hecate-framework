// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class CardDataTests {
  private readonly static CardView _view = new(new CardAxes(Vector3.UnitX, Vector3.UnitY),
    new CardAxes(Vector3.UnitZ, Vector3.UnitY), new Vector3(0.5f, 0.25f, 0.125f));

  private readonly static Billboard _person = new(new Vector3(1, 2, 3), new Vector2(2, 4),
    new Vector4(1, 0.5f, 0.25f, 0.75f)) {
    Facing = BillboardFacing.Upright, Pivot = new Vector2(0.5f, 0), Cutoff = 0.4f, Emission = 3,
    Source = new RectangleF(0.1f, 0.2f, 0.3f, 0.4f)
  };

  [Theory]
  [InlineData(BillboardFacing.Camera, 2, 0)]
  [InlineData(BillboardFacing.Upright, 0, 2)]
  [InlineData(BillboardFacing.Fixed, 2, 0)]
  public void EachFacingHasItsAxes(BillboardFacing facing, float x, float z) {
    var data = CardData.Create(_person with { Facing = facing }, _view);
    Assert.Equal(new Vector3(x, 0, z), Take(data.Right));
    Assert.Equal(new Vector3(0, 4, 0), Take(data.Up));
    Assert.Equal(_person.Position, Take(data.Corner) + Take(data.Right) / 2);
  }

  [Fact]
  public void KeepsTheMaskTheOpacityAndThePartOfTheImage() {
    var data = CardData.Create(_person, _view);
    Assert.Equal(0.4f, data.Corner.W);
    Assert.Equal(0.75f, data.Right.W);
    Assert.Equal(new Vector4(0.1f, 0.2f, 0.3f, 0.4f), data.Source);
    Assert.Equal(1, CardData.Create(_person with { Color = new Vector4(float.PositiveInfinity) }, _view).Right.W);
  }

  [Fact]
  public void AColorThatDoesNotDependOnTheSceneIsReady() {
    var unlit = CardData.Create(_person, _view);
    Assert.Equal(new Vector4(4, 2, 1, 1), unlit.Color);

    var ambient = CardData.Create(_person with { Lighting = BillboardLighting.Ambient }, _view);
    Assert.Equal(new Vector4(3.5f, 1.625f, 0.78125f, 1), ambient.Color);
  }

  [Fact]
  public void AnAdditiveOneDoesNotCover()
    => Assert.Equal(0, CardData.Create(_person with { Cutoff = 0, IsAdditive = true }, _view).Color.W);

  private static Vector3 Take(Vector4 value)
    => new(value.X, value.Y, value.Z);
}
