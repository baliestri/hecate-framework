// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Core;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class TextEffectTests {
  private readonly static FontFace _face = TestScreen.Face with { Reach = 6 };
  private readonly static Outline _outline = new(0xFF0000, 2);
  private readonly static Shadow _shadow = new(0x0000FF, 4, new Vector2(1, 2), 1, 0.5f);
  private readonly Signal<bool> _isSelected = new(false);

  [Fact]
  public void TheShadowAndTheOutlineOfALineAreBehindEveryLetter() {
    var plain = Draw(new Style()).ToArray();
    var quads = Draw(new Style { TextOutline = _outline, TextShadow = _shadow });
    Assert.Equal(6, quads.Count);
    Assert.All(quads.Take(2), quad => Assert.Equal((new Vector4(0, 0, 1, 0.5f), 4, 1, true),
      (quad.Color, quad.Blur, quad.Spread, quad.Range > 0)));
    Assert.All(quads.Skip(2).Take(2), quad => Assert.Equal((new Vector4(1, 0, 0, 1), 0, 2, true),
      (quad.Color, quad.Blur, quad.Spread, quad.Range > 0)));
    Assert.Equal(plain, quads.Skip(4));
  }

  [Fact]
  public void EachLineIsDrawnByItself()
    => Assert.Equal([true, false, true, false],
      Draw(new Style { TextOutline = _outline }, "a\nb").Select(quad => quad.Range > 0));

  [Fact]
  public void TheDistancesSurroundTheLetter() {
    var quads = Draw(new Style { TextOutline = _outline, TextShadow = _shadow }, "a");
    var (shadow, outline, letter) = (quads[0].Area, quads[1].Area, quads[2].Area);
    Assert.Equal(outline with { X = outline.X + 1, Y = outline.Y + 2 }, shadow);
    var margin = letter.X - outline.X;
    Assert.InRange(margin, _face.Reach, _face.Reach + 2);
    Assert.Equal(RectangleF.Inflate(letter, margin, margin), outline);
  }

  [Fact]
  public void TheyTakeNoSpace() {
    Assert.Equal(GetBox(new Style()), GetBox(new Style { TextOutline = _outline, TextShadow = _shadow }));

    RectangleF GetBox(Style style) {
      var stack = new TestStack([_face]);
      stack.Open(() => Compose.Column(Compose.Text("a long text in two lines").Style(style), TestScreen.Box(1, 1))
        .Width(150));
      return stack.Frame()[^1].Area;
    }
  }

  [Fact]
  public void TheyGrowWithTheElement() {
    var (normal, large) = (DrawAt(1), DrawAt(2));
    Assert.Equal((3, 3), (normal.Count, large.Count));
    foreach (var (before, after) in normal.Zip(large)) {
      Assert.Equal((before.Area.Width * 2, before.Area.Height * 2), (after.Area.Width, after.Area.Height));
      Assert.Equal((before.Range * 2, before.Spread * 2, before.Blur * 2), (after.Range, after.Spread, after.Blur));
    }

    static IReadOnlyList<UiQuad> DrawAt(float scale) {
      var stack = new TestStack([_face]);
      stack.Open(() => Compose.Text("a").Align(Alignment.Center)
        .Style(new Style { TextOutline = _outline, TextShadow = _shadow, Scale = scale }));
      return stack.Frame();
    }
  }

  [Fact]
  public void AShadowSmallerThanTheCharacterStaysOnTheScreen()
    => Assert.Equal(2, Draw(new Style { TextShadow = new Shadow(0, 6, Spread: -20) }, ".").Count);

  [Fact]
  public void TheyComeFromTheElementOutside() {
    var stack = new TestStack([_face]);
    stack.Open(() => Compose.Column(Compose.Text("a"),
      Compose.Text("b").Style(new Style { TextOutline = new Outline(0, 0) }),
      Compose.Text("c").Style(new Style { TextShadow = new Shadow(0, 0, Opacity: 0) }),
      Compose.Text("d").Style(new Style { TextOutline = new Outline(0x00FF00, 1) })).Style(new Style {
      TextOutline = _outline, TextShadow = _shadow
    }));
    // A shadow, an outline, and a letter; then without an outline, without a shadow, and with an outline of its own.
    Assert.Equal("SOa Sa Oa SGa".Replace(" ", "", StringComparison.Ordinal).ToCharArray(), stack.Frame().Select(quad =>
      quad switch { { Range: 0 } => 'a', { Blur: > 0 } => 'S', { Color.Y: 1 } => 'G', var _ => 'O' }));
  }

  [Fact]
  public void AHardShadowIsACopyOfTheLettersInAnyFont() {
    var stack = new TestStack();
    stack.Resize(1920, 2160);
    stack.Open(() => Compose.Text("ab").Style(new Style { TextShadow = new Shadow(0x0000FF, 0, new Vector2(1, 2)) }));
    var quads = stack.Frame();
    Assert.Equal(4, quads.Count);
    foreach (var (copy, letter) in quads.Take(2).Zip(quads.Skip(2))) {
      Assert.Equal(letter.Area with { X = letter.Area.X + 2, Y = letter.Area.Y + 4 }, copy.Area);
      Assert.Equal((letter.Source, 0, new Vector4(0, 0, 1, 1)), (copy.Source, copy.Range, copy.Color));
    }
  }

  [Theory]
  [InlineData(6.5f, 0, 0, "6.5")]
  [InlineData(0, 4, 3, "7")]
  [InlineData(0, 7, -2, "7")]
  public void GoingBeyondTheReachOfTheFontIsAnError(float thickness, float blur, float spread, string needed) {
    var style = new Style { TextOutline = new Outline(0, thickness), TextShadow = new Shadow(0, blur, Spread: spread) };
    var message = Assert.Throws<InvalidOperationException>(() => Draw(style)).Message;
    Assert.Contains(_face.Path, message, StringComparison.Ordinal);
    Assert.Contains(needed, message, StringComparison.Ordinal);
  }

  [Fact]
  public void WhatIsInheritedNeedsReachToo() {
    var stack = new TestStack();
    Assert.Throws<InvalidOperationException>(() => stack.Open(() => Compose.Column(Compose.Text("a"))
      .Style(new Style { TextOutline = _outline })));
  }

  [Theory]
  [InlineData(-1)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void AReachThatCannotBeDrawnThrows(float reach)
    => Assert.Throws<ArgumentOutOfRangeException>(() => TestScreen.Face with { Reach = reach });

  [Fact]
  public void TheyFollowTheSizeOfTheWindow() {
    var stack = new TestStack([_face]);
    stack.Open(() => Compose.Text("a").Style(new Style { TextOutline = new Outline(0, 1.5f), TextShadow = _shadow }));
    stack.Resize(1920, 2160);
    var large = stack.Frame().ToArray();
    Assert.Equal((8, 2, 3), (large[0].Blur, large[0].Spread, large[1].Spread));
    // An outline has at least a pixel, which a small window would otherwise lose.
    stack.Resize(700, 400);
    Assert.Equal(1, stack.Frame()[1].Spread);
  }

  [Fact]
  public void WhileTheWindowChangesTheyStretchWithTheLetters() {
    var stack = new TestStack([_face]);
    stack.Open(() => Compose.Text("a").Style(new Style { TextOutline = _outline }));
    var before = stack.Frame().ToArray();
    stack.Stretch(1920, 1620);
    var after = stack.Frame();
    Assert.Equal((before[0].Source, before[0].Range * 1.5f, 3), (after[0].Source, after[0].Range, after[0].Spread));
    Assert.Equal(before[0].Area.Width * 1.5f, after[0].Area.Width, 0.01f);
  }

  [Fact]
  public void AStateChangesThemLittleByLittle() {
    var stack = Open(new Style {
      TextOutline = _outline, TextShadow = new Shadow(0xFF0000, 2), Motion = Motion.Smooth(1),
      Selected = new StyleVariation {
        TextOutline = new Outline(0x0000FF, 4), TextShadow = new Shadow(0x0000FF, 4, new Vector2(4, 0))
      }
    });
    var place = stack.Frame()[0].Area.X;
    _isSelected.Value = true;
    stack.Frame();
    var quads = stack.Frame(seconds: 0.5f);
    Assert.Equal((new Vector4(0.5f, 0, 0.5f, 1), 3, place + 2), (quads[0].Color, quads[0].Blur, quads[0].Area.X));
    Assert.Equal((new Vector4(0.5f, 0, 0.5f, 1), 3), (quads[1].Color, quads[1].Spread));
  }

  [Fact]
  public void OneThatAppearsOnlyChangesItsOpacity() {
    var stack = Open(new Style {
      Motion = Motion.Smooth(1), Selected = new StyleVariation { TextOutline = _outline, TextShadow = _shadow }
    });
    Assert.Single(stack.Frame());
    _isSelected.Value = true;
    stack.Frame();
    AssertHalf(stack.Frame(seconds: 0.5f));
    stack.Frame(seconds: 0.5f);
    _isSelected.Value = false;
    stack.Frame();
    AssertHalf(stack.Frame(seconds: 0.5f));
    Assert.Single(stack.Frame(seconds: 0.5f));

    static void AssertHalf(IReadOnlyList<UiQuad> quads) {
      Assert.Equal((0.25f, 4, 1), (quads[0].Color.W, quads[0].Blur, quads[0].Spread));
      Assert.Equal((0.5f, 2), (quads[1].Color.W, quads[1].Spread));
    }
  }

  [Fact]
  public void AMotionBetweenTwoThatUseTheWholeReachStaysInIt() {
    // Some of the values between 3.3 and 3.3 are a little larger than it.
    var face = _face with { Reach = 3.3f };
    var stack = new TestStack([face]);
    stack.Open(() => Compose.Text("a").Style(new Style {
      TextOutline = new Outline(0, 3.3f), TextShadow = new Shadow(0, 3.3f), Motion = Motion.Smooth(1),
      Selected = new StyleVariation
        { TextOutline = new Outline(0xFFFFFF, 3.3f), TextShadow = new Shadow(0xFFFFFF, 3.3f) }
    }).Selected(Bind.OneWay(() => _isSelected.Value)));
    stack.Frame();
    _isSelected.Value = true;
    for (var frame = 0; frame < 500; frame++) Assert.Equal(3, stack.Frame(seconds: 0.002f).Count);
  }

  [Fact]
  public void TwoElementsThatChangeTogetherDoNotWaitForEachOther() {
    var style = new Style { Motion = Motion.Smooth(1) };
    var stack = new TestStack([_face]);
    stack.Open(() => Compose.Stack(Compose.Text("a").Style(style with {
      Selected = new StyleVariation { Outline = new Outline(0, 1) }
    }).Selected(Bind.OneWay(() => _isSelected.Value))).Style(style with {
      TextOutline = _outline, Selected = new StyleVariation { TextOutline = new Outline(0x0000FF, 4) }
    }).Selected(Bind.OneWay(() => _isSelected.Value)));
    stack.Frame();
    _isSelected.Value = true;
    stack.Frame();
    Assert.Equal(3, Assert.Single(stack.Frame(seconds: 0.5f), quad => quad.Range > 0).Spread);
  }

  [Fact]
  public void AFieldUsesThemButItsCaretDoesNot() {
    var stack = new TestStack([_face]);
    var text = new Signal<string>("ab");
    stack.Open(() => Compose.TextField(Bind.TwoWay(text), 9)
      .Style(new Style { TextOutline = _outline, TextShadow = _shadow }));
    stack.Click(5, 5);
    Assert.Equal([true, true, true, true, false, false, false], stack.Frame().Select(quad => quad.Range > 0));
  }

  [Fact]
  public void WhatIsHiddenIsNotDrawn() {
    var stack = new TestStack([_face]);
    stack.Open(() => Compose.Scroll(Compose.Text("a\na\na\na\na\na")).Height(20)
      .Style(new Style { TextOutline = _outline }));
    var quads = stack.Frame();
    Assert.InRange(quads.Count, 2, 4);
    Assert.All(quads, quad => Assert.True(quad.Area.IntersectsWith(quad.Clip)));
  }

  [Fact]
  public void DrawingThemCreatesNoGarbage() {
    var stack = Open(new Style {
      TextOutline = _outline, TextShadow = _shadow, Motion = Motion.Smooth(1000),
      Selected = new StyleVariation { TextOutline = new Outline(0x0000FF, 4), TextColor = 0x00FF00 }
    });
    _isSelected.Value = true;
    Assert.Equal(3, stack.Frame().Count);
    Assert.Equal(0, Garbage.Measure(_ => stack.Draw(0.01f)));
  }

  private static IReadOnlyList<UiQuad> Draw(Style style, string text = "ab") {
    var stack = new TestStack([_face]);
    stack.Open(() => Compose.Text(text).Style(style));
    return stack.Frame();
  }

  private TestStack Open(Style style) {
    var stack = new TestStack([_face]);
    stack.Open(() => Compose.Text("a").Style(style).Selected(Bind.OneWay(() => _isSelected.Value)));
    return stack;
  }
}
