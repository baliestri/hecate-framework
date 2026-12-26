// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class ButtonBarTests {
  private readonly static ButtonStyle _style = new(Vector4.Zero, Vector4.UnitX, Vector4.UnitY, Vector4.One);
  private readonly ButtonBar _bar = new(TestFont.Create(), ["a", "a", "a"]);

  [Fact]
  public void ButtonsAreCenteredAtTheBottomInOrder() {
    _bar.Arrange(new RectangleF(10, 10, 600, 400));
    var areas = GetAreas(null, null);
    Assert.Equal(410, areas[0].Bottom);
    Assert.All(areas, area => Assert.Equal(_bar.Top, area.Y));
    Assert.True(areas[0].Right < areas[1].Left && areas[1].Right < areas[2].Left);
    Assert.InRange((areas[0].Left + areas[2].Right) / 2, 309, 311);
  }

  [Fact]
  public void NarrowAreasUseMoreRows() {
    _bar.Arrange(new RectangleF(0, 0, 1, 400));
    var areas = GetAreas(null, null);
    Assert.True(areas[0].Bottom < areas[1].Top && areas[1].Bottom < areas[2].Top);
    Assert.Equal(400, areas[2].Bottom);
  }

  [Fact]
  public void FindsTheButtonUnderAPoint() {
    _bar.Arrange(new RectangleF(0, 0, 600, 400));
    var area = GetAreas(null, null)[1];
    Assert.Equal(1, _bar.Find(new Vector2(area.X + 1, area.Y + 1)));
    Assert.Null(_bar.Find(new Vector2(area.X - 1, area.Y + 1)));
    Assert.Null(_bar.Find(Vector2.Zero));
  }

  [Fact]
  public void SelectionIsStrongerThanThePointer() {
    _bar.Arrange(new RectangleF(0, 0, 600, 400));
    var canvas = Draw(1, 1);
    Assert.Equal([_style.Fill, _style.SelectedFill, _style.Fill], GetFills(canvas));
    Assert.Equal([_style.HoveredFill, _style.SelectedFill, _style.Fill], GetFills(Draw(0, 1)));
  }

  private Canvas Draw(int? hovered, int? selected) {
    var canvas = new Canvas(TestFont.Create());
    canvas.Begin(new Vector2(600, 400));
    _bar.Draw(canvas, _style, hovered, selected);
    return canvas;
  }

  private RectangleF[] GetAreas(int? hovered, int? selected)
    => [.. Draw(hovered, selected).Quads.Where(quad => quad.Radius > 0).Select(quad => quad.Area)];

  private static IEnumerable<Vector4> GetFills(Canvas canvas)
    => canvas.Quads.Where(quad => quad.Radius > 0).Select(quad => quad.Color);
}
