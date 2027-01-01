// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Core;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class RichTextTests : IDisposable {
  private const string TEXT = "  The  quick brown fox\n\njumps over a verylongwordthatdoesnotfit, and it ends here. ";
  private readonly static FontFace _face = TestScreen.Face with { Reach = 4 };

  /// <summary>It is twice as wide as tall.</summary>
  private readonly ImageFile _image = TestImage.Create();

  private readonly Signal<TextRun[]> _runs = new([]);

  public void Dispose()
    => File.Delete(_image.Path);

  [Theory]
  [InlineData(1)]
  [InlineData(60)]
  [InlineData(90)]
  [InlineData(133)]
  [InlineData(200)]
  [InlineData(900)]
  public void OneRunIsTheSameAsAText(float width)
    => Assert.Equal(DrawText(TEXT, width), Draw(width, TEXT));

  [Theory]
  [InlineData(60)]
  [InlineData(133)]
  [InlineData(200)]
  [InlineData(900)]
  public void WhereTheRunsAreDividedChangesNothing(float width) {
    var whole = DrawText(TEXT, width);
    for (var index = 0; index <= TEXT.Length; index++) {
      var parts = Draw(width, TEXT[..index], "", TEXT[index..]);
      Assert.Equal(whole.Select(quad => quad.Source), parts.Select(quad => quad.Source));
      Assert.All(whole.Zip(parts), pair => Assert.Equal(pair.First.Area.Location, pair.Second.Area.Location));
    }
  }

  [Fact]
  public void EachRunMayHaveItsColor() {
    _runs.Value = ["a", new TextRun("b") { Color = 0xFF0000 }, _image, new TextRun(_image) { Color = 0x0000FF }];
    var stack = Open(new Style { TextColor = 0x00FF00 });
    Assert.Equal([new Vector4(0, 1, 0, 1), new Vector4(1, 0, 0, 1), Vector4.One, new Vector4(0, 0, 1, 1)],
      stack.Frame().Select(quad => quad.Color));
  }

  [Theory]
  [InlineData(1080)]
  [InlineData(1620)]
  public void AnImageIsAsTallAsACapitalLetterAndStaysOnTheBaseline(float height) {
    _runs.Value = ["H", _image, "H"];
    var stack = Open(new Style());
    stack.Resize(1920, height);
    var quads = stack.Frame();
    var (letter, image, next) = (quads[0].Area, quads[1].Area, quads[2].Area);
    Assert.Equal((letter.Y, image.Height * 2), (image.Y, image.Width));
    // The round ends of this letter go a little below the baseline.
    Assert.InRange(letter.Bottom - image.Bottom, 0, 1);
    Assert.Equal((MathF.Round(image.X), MathF.Round(image.Y)), (image.X, image.Y));
    Assert.InRange(image.X, letter.Right - 1, letter.Right + 4);
    Assert.InRange(next.X, image.Right - 1, image.Right + 4);
  }

  [Fact]
  public void ALineCannotBreakBetweenAnImageAndALetter() {
    // Each character of the first word, and the image with the letters beside it, would fit in the first line.
    var width = Draw(900, "aaa b", _image)[^1].Area.Right + 1;
    var quads = Draw(width, "aaa b", _image, "b");
    var line = quads[0].Area.Y;
    Assert.All(quads.Take(3), quad => Assert.Equal(line, quad.Area.Y));
    Assert.All(quads.Skip(3), quad => Assert.True(quad.Area.Y > line + 10));
    Assert.Equal(quads[0].Area.X, quads[3].Area.X, 2f);
  }

  [Fact]
  public void AnImageMayEndALine() {
    var quads = Draw(1, _image, " ", _image);
    Assert.Equal(2, quads.Length);
    Assert.Equal((0, 0), (quads[0].Area.X, quads[1].Area.X));
    Assert.True(quads[1].Area.Y > quads[0].Area.Y);
  }

  [Fact]
  public void NothingToShowTakesOneLine() {
    Assert.Equal(GetBox(Compose.Text("")), GetBox(Compose.RichText((TextRun[])[])));
    Assert.Equal(GetBox(Compose.Text("\n")), GetBox(Compose.RichText((TextRun[])["", "\n", ""])));

    static RectangleF GetBox(Element text) {
      var stack = new TestStack();
      stack.Open(() => Compose.Column(text, TestScreen.Box(1, 1)));
      return Assert.Single(stack.Frame()).Area;
    }
  }

  [Fact]
  public void TheShadowsAndTheOutlinesOfALineAreBehindEveryRun() {
    _runs.Value = ["a", _image, "b"];
    var stack = Open(new Style { TextOutline = new Outline(0, 2), TextShadow = new Shadow(0, 4) });
    Assert.Equal([(true, 4), (true, 4), (true, 0), (true, 0), (false, 0), (false, 0), (false, 0)],
      stack.Frame().Select(quad => (quad.Range > 0, quad.Blur)));
  }

  [Fact]
  public void AnImageIsOneCharacterOfTheOnesThatAppear() {
    _runs.Value = ["a", _image, "b"];
    var stack = Reveal();
    Assert.Empty(stack.Frame());
    Assert.Single(stack.Frame(seconds: 0.25f));
    Assert.Equal(2, stack.Frame(seconds: 0.25f).Count);
    Assert.Equal(3, stack.Frame(seconds: 0.25f).Count);
  }

  [Fact]
  public void OnlyAnotherTextStartsAgain() {
    _runs.Value = ["a", _image];
    var stack = Reveal();
    Assert.Equal(2, stack.Frame(seconds: 9).Count);
    _runs.Value = ["a", _image];
    Assert.Equal(2, stack.Frame().Count);
    _runs.Value = ["a", new TextRun(_image) { Color = 0 }];
    Assert.Empty(stack.Frame());
  }

  [Fact]
  public void WhatIsMissingIsAnError() {
    Assert.Throws<ArgumentNullException>(() => new TextRun((string)null!));
    Assert.Throws<ArgumentNullException>(() => new TextRun((ImageFile)null!));
    _runs.Value = [null!];
    Assert.Throws<ArgumentNullException>(() => Open(new Style()));
    _runs.Value = [new ImageFile("other.png")];
    Assert.Throws<InvalidOperationException>(() => Open(new Style()));
  }

  [Fact]
  public void AListThatDoesNotChangeCreatesNoGarbage() {
    _runs.Value = ["some text ", _image, new TextRun(" and more") { Color = 0xFF0000 }];
    var stack = Open(new Style { TextOutline = new Outline(0, 2) });
    Assert.NotEmpty(stack.Frame());
    Assert.Equal(0, Garbage.Measure(_ => stack.Draw(0.01f)));
  }

  private UiQuad[] Draw(float width, params TextRun[] runs)
    => Draw(Compose.RichText(runs), width);

  private UiQuad[] DrawText(string text, float width)
    => Draw(Compose.Text(text), width);

  private UiQuad[] Draw(Element text, float width) {
    var stack = new TestStack(images: _image);
    stack.Open(() => text.Width(width).Align(Alignment.TopLeft));
    return [.. stack.Frame()];
  }

  private TestStack Open(Style style) {
    var stack = new TestStack([_face], images: _image);
    stack.Open(() => Compose.RichText(Bind.OneWay(_runs)).Style(style));
    return stack;
  }

  private TestStack Reveal() {
    var stack = new TestStack(images: _image);
    stack.Open(() => Compose.RichText(Bind.OneWay(_runs)).Reveal(4));
    return stack;
  }
}
