// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class GradientTests {
  private readonly static Vector4 _red = new(1, 0, 0, 1);
  private readonly static Vector4 _green = new(0, 1, 0, 1);
  private readonly static Vector4 _blue = new(0, 0, 1, 1);
  private readonly Signal<bool> _isSelected = new(false);
  private readonly TestStack _stack = new();

  [Fact]
  public void AGradientGoesDownByDefault() {
    Open(Fill.Gradient(0xFF0000, 0x0000FF, radius: new Corners(1, 2, 3, 4), fromOpacity: 0.5f, toOpacity: 0.25f), null);
    var quad = Assert.Single(_stack.Frame());
    Assert.Equal((_red with { W = 0.5f }, _blue with { W = 0.25f }, FillDirection.Down, new Corners(1, 2, 3, 4)),
      (quad.Color, quad.EndColor, quad.Direction, quad.Radius));
  }

  [Fact]
  public void AGradientWithOneInvisibleEndIsDrawn() {
    Open(Fill.Gradient(0xFF0000, 0x0000FF, fromOpacity: 0), null);
    Assert.Single(_stack.Frame());
    Open(Fill.Gradient(0xFF0000, 0x0000FF, fromOpacity: 0, toOpacity: 0), null);
    Assert.Single(_stack.Frame());
  }

  [Fact]
  public void EachEndChangesLittleByLittle() {
    Open(Fill.Gradient(0xFF0000, 0x0000FF, FillDirection.Left), Fill.Gradient(0x0000FF, 0x00FF00, FillDirection.Left));
    AssertHalf((_red + _blue) / 2, (_blue + _green) / 2, FillDirection.Left);
  }

  [Fact]
  public void AColorBecomesAGradientLittleByLittle() {
    Open(Fill.Color(0xFF0000), Fill.Gradient(0x0000FF, 0x00FF00, FillDirection.Up));
    AssertHalf((_red + _blue) / 2, (_red + _green) / 2, FillDirection.Up);
  }

  [Fact]
  public void AGradientBecomesAColorLittleByLittle() {
    Open(Fill.Gradient(0x0000FF, 0x00FF00, FillDirection.Up), Fill.Color(0xFF0000));
    AssertHalf((_red + _blue) / 2, (_red + _green) / 2, FillDirection.Up);
    var quad = Assert.Single(_stack.Frame(seconds: 0.5f));
    Assert.Equal((_red, _red), (quad.Color, quad.EndColor));
  }

  [Fact]
  public void AnotherDirectionIsUsedAtOnce() {
    Open(Fill.Gradient(0xFF0000, 0x0000FF), Fill.Gradient(0x0000FF, 0x00FF00, FillDirection.Up));
    AssertHalf(_blue, _green, FillDirection.Up);
  }

  [Fact]
  public void AGradientAppearsWithItsOwnColors() {
    Open(null, Fill.Gradient(0xFF0000, 0x0000FF, toOpacity: 0.5f));
    AssertHalf(_red with { W = 0.5f }, _blue with { W = 0.25f }, FillDirection.Down);
    _isSelected.Value = false;
    _stack.Frame();
    var quad = Assert.Single(_stack.Frame(seconds: 0.5f));
    Assert.Equal((_red with { W = 0.25f }, _blue with { W = 0.125f }), (quad.Color, quad.EndColor));
  }

  [Fact]
  public void EachCornerChangesLittleByLittle() {
    Open(Fill.Color(0xFF0000, new Corners(0, 10, 20, 30)), Fill.Color(0xFF0000, new Corners(10, 20, 20, 10)));
    _isSelected.Value = true;
    _stack.Frame();
    Assert.Equal(new Corners(5, 15, 20, 20), Assert.Single(_stack.Frame(seconds: 0.5f)).Radius);
  }

  [Fact]
  public void TheFocusRingFollowsEachCorner() {
    _stack.Resize(1920, 2160);
    _stack.Open(() => Compose.Stack().Width(100).Height(100).Style(new Style {
      Background = Fill.Color(0xFF0000, new Corners(1, 2, 3, 4)), Outline = new Outline(0xFFFFFF, 1)
    }));
    Assert.Equal([new Corners(2, 4, 6, 8), new Corners(2, 4, 6, 8)], _stack.Frame().Select(quad => quad.Radius));
  }

  /// <summary>Selects the element, and compares its rectangle in the middle of the change.</summary>
  private void AssertHalf(Vector4 from, Vector4 to, FillDirection direction) {
    _isSelected.Value = true;
    _stack.Frame();
    var quad = Assert.Single(_stack.Frame(seconds: 0.5f));
    Assert.Equal((from, to, direction), (quad.Color, quad.EndColor, quad.Direction));
  }

  private void Open(Fill? background, Fill? selected)
    => _stack.Open(() => Compose.Stack().Width(100).Height(100).Selected(Bind.OneWay(() => _isSelected.Value)).Style(
      new Style {
        Background = background, Motion = Motion.Smooth(1), Selected = new StyleVariation { Background = selected }
      }));

  [Fact]
  public void AMaskWithInvisibleTextIsInvisible() {
    var look = new FillLook(null, Vector4.One, default, 0) { IsMask = true }.In(new Vector4(1, 0, 0, 0));
    Assert.Equal(new Vector4(1, 0, 0, 0), look.Color);
    Assert.Equal(look.Color, look.EndColor);
  }
}
