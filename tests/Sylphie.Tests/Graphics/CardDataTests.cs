// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class CardDataTests {
  private const float OFFSET = 0.06f;

  private readonly static CardView _view = new(new CardAxes(Vector3.UnitX, Vector3.UnitY),
    new CardAxes(Vector3.UnitZ, Vector3.UnitY), new CardAxes(-Vector3.UnitX, Vector3.UnitY),
    new Vector3(0.5f, 0.25f, 0.125f), OFFSET);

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
    Assert.Equal(((float)CardLight.None, 0), (unlit.ShadowCorner.W, unlit.Up.W));

    var ambient = CardData.Create(_person with { Lighting = BillboardLighting.Ambient }, _view);
    Assert.Equal(new Vector4(3.5f, 1.625f, 0.78125f, 1), ambient.Color);
    Assert.Equal((float)CardLight.None, ambient.ShadowCorner.W);
  }

  [Theory]
  [InlineData(BillboardFacing.Camera, CardLight.Turning)]
  [InlineData(BillboardFacing.Upright, CardLight.Turning)]
  [InlineData(BillboardFacing.Fixed, CardLight.Surface)]
  public void TheSceneLightsWhatTurnsInAnotherWay(BillboardFacing facing, object light) {
    var data = CardData.Create(_person with { Facing = facing, Lighting = BillboardLighting.Full }, _view);
    Assert.Equal((float)(CardLight)light, data.ShadowCorner.W);
    Assert.Equal(new Vector4(1, 0.5f, 0.25f, 1), data.Color);
    Assert.Equal(3, data.Up.W);
  }

  [Theory]
  [InlineData(BillboardFacing.Camera)]
  [InlineData(BillboardFacing.Upright)]
  public void TheShadowOfWhatTurnsStandsAndFacesTheSun(BillboardFacing facing) {
    var data = CardData.Create(_person with { Facing = facing, CastsShadow = true }, _view);
    Assert.Equal(new Vector4(-2, 0, 0, 1), data.ShadowRight);
    Assert.Equal(new Vector4(0, 4, 0, OFFSET), data.ShadowUp);
    // From the feet, whatever the camera sees.
    Assert.Equal(_person.Position, Take(data.ShadowCorner) + Take(data.ShadowRight) / 2);
  }

  [Fact]
  public void TheShadowOfAFixedOneIsItsOwn() {
    var data = CardData.Create(_person with { Facing = BillboardFacing.Fixed, Rotation = 1 }, _view);
    Assert.Equal((Take(data.Corner), Take(data.Right), Take(data.Up)),
      (Take(data.ShadowCorner), Take(data.ShadowRight), Take(data.ShadowUp)));
    Assert.Equal((0, 0), (data.ShadowRight.W, data.ShadowUp.W));
  }

  [Fact]
  public void AnAdditiveOneDoesNotCover()
    => Assert.Equal(0, CardData.Create(_person with { Cutoff = 0, IsAdditive = true }, _view).Color.W);

  private static Vector3 Take(Vector4 value)
    => new(value.X, value.Y, value.Z);
}
