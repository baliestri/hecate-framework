// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Core;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class ShadowTests {
  private readonly static Shadow _shadow = new(0x000000, 10, new Vector2(2, 4), 1, 0.5f);
  private readonly Signal<bool> _isSelected = new(false);

  [Fact]
  public void AShadowComesBeforeTheBackgroundAndFollowsItsCorners() {
    var stack = new TestStack();
    stack.Resize(1920, 2160);
    stack.Open(() => Create(new Style {
      Background = Fill.Color(0xFF0000, new Corners(1, 2, 3, 4)), Outline = new Outline(0xFFFFFF, 1), Shadow = _shadow
    }));
    var quads = stack.Frame();
    Assert.Equal([true, false, false], quads.Select(quad => quad.IsOutside));
    Assert.Equal((new RectangleF(0, 0, 200, 200), 20, new Vector2(4, 8), 2, new Corners(2, 4, 6, 8), 0.5f),
      (quads[0].Area, quads[0].Blur, quads[0].Offset, quads[0].Spread, quads[0].Radius, quads[0].Color.W));
  }

  [Fact]
  public void AShadowTakesNoSpaceAndLetsThePointerPass() {
    var stack = new TestStack();
    stack.Open(() => Compose.Row(Create(new Style { Shadow = _shadow }), TestScreen.Box(10, 10)));
    Assert.Equal(new RectangleF(100, 0, 10, 10), stack.Frame()[^1].Area);
    stack.MovePointer(10, 10);
    Assert.False(stack.Screens.IsPointerOver);
  }

  [Fact]
  public void OnlyAPlainBackgroundHidesWhatIsBehindIt() {
    var image = TestImage.Create();
    try {
      var stack = new TestStack(images: image);
      stack.Open(() => Compose.Row(Create(new Style { Shadow = _shadow }),
        Create(new Style { Shadow = _shadow, Background = Fill.Gradient(0xFF0000, 0x00FF00, toOpacity: 0) }),
        Create(new Style { Shadow = _shadow, Background = Fill.Image(image, radius: 50) }),
        Create(new Style { Shadow = _shadow, Background = Fill.Image(image, 1) })));
      Assert.Equal([(false, 0), (true, 0), (false, 50), (false, 0)],
        stack.Frame().Where(quad => quad.Blur > 0).Select(quad => (quad.IsOutside, quad.Radius.TopLeft)));
    }
    finally { File.Delete(image.Path); }
  }

  [Fact]
  public void AStateChangesTheShadowLittleByLittle() {
    var stack = new TestStack();
    stack.Open(() => Create(new Style {
      Shadow = new Shadow(0xFF0000, 10, new Vector2(0, 4)), Motion = Motion.Smooth(1),
      Selected = new StyleVariation { Shadow = new Shadow(0x0000FF, 20, new Vector2(8, 0), 6) }
    }));
    _isSelected.Value = true;
    stack.Frame();
    var quad = Assert.Single(stack.Frame(seconds: 0.5f));
    Assert.Equal((new Vector4(0.5f, 0, 0.5f, 1), 15, new Vector2(4, 2), 3),
      (quad.Color, quad.Blur, quad.Offset, quad.Spread));
  }

  [Fact]
  public void AShadowAppearsWithItsOwnShape() {
    var stack = new TestStack();
    stack.Open(() => Create(new Style {
      Motion = Motion.Smooth(1), Selected = new StyleVariation { Shadow = _shadow }
    }));
    _isSelected.Value = true;
    Assert.Empty(stack.Frame());
    AssertHalf(Assert.Single(stack.Frame(seconds: 0.5f)));
    stack.Frame(seconds: 0.5f);
    _isSelected.Value = false;
    stack.Frame();
    AssertHalf(Assert.Single(stack.Frame(seconds: 0.5f)));
    Assert.Empty(stack.Frame(seconds: 0.5f));

    static void AssertHalf(UiQuad quad) {
      Assert.Equal((0.25f, 10, new Vector2(2, 4), 1), (quad.Color.W, quad.Blur, quad.Offset, quad.Spread));
    }
  }

  [Theory]
  [InlineData(-1, 0, 0)]
  [InlineData(float.NaN, 0, 0)]
  [InlineData(float.PositiveInfinity, 0, 0)]
  [InlineData(0, float.NaN, 0)]
  [InlineData(0, 0, float.PositiveInfinity)]
  public void AShadowThatCannotBeDrawnThrows(float blur, float offset, float spread) {
    Assert.ThrowsAny<ArgumentException>(() => new Shadow(0, blur, new Vector2(0, offset), spread));
    Assert.ThrowsAny<ArgumentException>(() => new Shadow(0, 0) {
      Blur = blur, Offset = new Vector2(offset, 0), Spread = spread
    });
  }

  [Fact]
  public void AChangingShadowCreatesNoGarbage() {
    var stack = new TestStack();
    stack.Open(() => Create(new Style {
      Background = Fill.Gradient(0xFF0000, 0x00FF00), Shadow = _shadow, Motion = Motion.Smooth(100),
      Selected = new StyleVariation
        { Background = Fill.Gradient(0x0000FF, 0x00FF00), Shadow = new Shadow(0xFFFFFF, 30) }
    }));
    _isSelected.Value = true;
    Assert.Equal(2, stack.Frame().Count);
    // Other threads of the suite may disturb a round, but not all of them.
    var least = Enumerable.Range(0, 10).Min(_ =>
    {
      var before = GC.GetAllocatedBytesForCurrentThread();
      for (var frame = 0; frame < 50; frame++) stack.Draw(0.01f);

      return GC.GetAllocatedBytesForCurrentThread() - before;
    });
    Assert.Equal(0, least);
  }

  [Fact]
  public void AnImageWithABorderHasNoRadius() {
    var image = new ImageFile("a.png");
    Assert.Throws<ArgumentException>(() => Fill.Image(image, 4, radius: 8));
    Assert.NotNull(Fill.Image(image, 4));
  }

  [Fact]
  public void AnImageHasRoundCorners() {
    var image = TestImage.Create();
    try {
      var stack = new TestStack(images: image);
      stack.Resize(1920, 2160);
      stack.Open(() => Create(new Style { Background = Fill.Image(image, radius: 20) }));
      Assert.Equal(40, Assert.Single(stack.Frame()).Radius);
    }
    finally { File.Delete(image.Path); }
  }

  private Element Create(Style style)
    => Compose.Stack().Width(100).Height(100).Align(Alignment.TopLeft).Style(style)
      .Selected(Bind.OneWay(() => _isSelected.Value));
}
