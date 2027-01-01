// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Core;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class OutlineTests {
  private readonly Signal<bool> _isSelected = new(false);
  private readonly TestStack _stack = new();

  [Fact]
  public void TheOutlineFollowsTheEdgesBetweenTheBackgroundAndTheContent() {
    _stack.Open(() => Compose.Stack(TestScreen.Box(10, 10)).Width(100).Height(50).Align(Alignment.TopLeft)
      .Style(new Style { Background = Fill.Color(0x0000FF, 8), Outline = new Outline(0xFF0000, 3, 0.5f) }));
    var quads = _stack.Frame();
    Assert.Equal([0, 3, 0], quads.Select(quad => quad.Thickness));
    Assert.Equal((new RectangleF(0, 0, 100, 50), new Vector4(1, 0, 0, 0.5f), 8),
      (quads[1].Area, quads[1].Color, quads[1].Radius.TopLeft));
  }

  [Fact]
  public void SmallWindowsKeepAtLeastAPixel() {
    _stack.Resize(960, 540);
    _stack.Open(() => Compose.Row(Create(new Style { Outline = new Outline(0xFF0000, 1) }),
      Create(new Style { Outline = new Outline(0xFF0000, 4) })));
    Assert.Equal([1, 2], _stack.Frame().Select(quad => quad.Thickness));
  }

  [Fact]
  public void AnOutlineAloneLetsThePointerPass() {
    _stack.Open(() => Create(new Style { Outline = new Outline(0xFF0000, 3) }));
    _stack.MovePointer(10, 10);
    Assert.False(_stack.Screens.IsPointerOver);
  }

  [Fact]
  public void AStateChangesTheOutlineLittleByLittle() {
    _stack.Open(() => Create(new Style {
      Outline = new Outline(0xFF0000, 2), Motion = Motion.Smooth(1),
      Selected = new StyleVariation { Outline = new Outline(0x0000FF, 6) }
    }));
    _isSelected.Value = true;
    AssertOutline(0, 2, new Vector4(1, 0, 0, 1));
    AssertOutline(0.5f, 4, new Vector4(0.5f, 0, 0.5f, 1));
    _isSelected.Value = false;
    AssertOutline(0, 4, new Vector4(0.5f, 0, 0.5f, 1));
    AssertOutline(1, 2, new Vector4(1, 0, 0, 1));
  }

  [Fact]
  public void AnOutlineAppearsWithItsOwnColorAndThickness() {
    _stack.Open(() => Create(new Style {
      Motion = Motion.Smooth(1), Selected = new StyleVariation { Outline = new Outline(0x00FF00, 3) }
    }));
    _isSelected.Value = true;
    Assert.Empty(_stack.Frame());
    AssertOutline(0.5f, 3, new Vector4(0, 1, 0, 0.5f));
    _isSelected.Value = false;
    AssertOutline(0, 3, new Vector4(0, 1, 0, 0.5f));
    Assert.Empty(_stack.Frame(seconds: 1));
  }

  private void AssertOutline(float seconds, float thickness, Vector4 color) {
    var quad = Assert.Single(_stack.Frame(seconds: seconds));
    Assert.Equal((thickness, color), (quad.Thickness, quad.Color));
  }

  private Element Create(Style style)
    => Compose.Stack().Width(100).Height(100).Style(style).Selected(Bind.OneWay(() => _isSelected.Value));
}
