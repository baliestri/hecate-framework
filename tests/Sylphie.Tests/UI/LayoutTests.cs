// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.UI;
using static Sylphie.Tests.UI.TestScreen;
using Fill = Sylphie.UI.Fill;

namespace Sylphie.Tests.UI;

public sealed class LayoutTests : IDisposable {
  private readonly ImageFile _image = TestImage.Create();

  public void Dispose()
    => File.Delete(_image.Path);

  [Fact]
  public void AColumnSharesTheHeightThatIsLeft()
    => Check(() => Compose.Column(10, Box(100, 50), Fill().Grow(), Fill().Grow(3), Box(100, 100)),
      new RectangleF(0, 0, 100, 50), new RectangleF(0, 60, 1920, 225), new RectangleF(0, 295, 1920, 675),
      new RectangleF(0, 980, 100, 100));

  [Fact]
  public void ARowPushesWithASpacerAndFillsItsHeight()
    => Check(() => Compose.Row(Box(100, 50), Compose.Spacer(), Fill().Width(20)), new RectangleF(0, 0, 100, 50),
      new RectangleF(1900, 0, 20, 1080));

  [Theory]
  [InlineData(Alignment.TopLeft, 0, 0)]
  [InlineData(Alignment.Top, 910, 0)]
  [InlineData(Alignment.TopRight, 1820, 0)]
  [InlineData(Alignment.Left, 0, 520)]
  [InlineData(Alignment.Center, 910, 520)]
  [InlineData(Alignment.Right, 1820, 520)]
  [InlineData(Alignment.BottomLeft, 0, 1040)]
  [InlineData(Alignment.Bottom, 910, 1040)]
  [InlineData(Alignment.BottomRight, 1820, 1040)]
  public void AlignsInAStack(Alignment alignment, float x, float y)
    => Check(() => Compose.Stack(Box(100, 40).Align(alignment)), new RectangleF(x, y, 100, 40));

  [Fact]
  public void AnAlignedColumnIsAsWideAsItsWidestChild()
    => Check(() => Compose.Column(Box(100, 40), Fill().Height(20), Box(50, 10).Align(Alignment.TopRight))
        .Align(Alignment.TopRight), new RectangleF(1820, 0, 100, 40), new RectangleF(1820, 40, 100, 20),
      new RectangleF(1870, 60, 50, 10));

  [Fact]
  public void AGridHasEqualColumnsAndRowsAsTallAsNeeded()
    => Check(() => Compose.Grid(2, 10, Box(30, 20), Box(100, 50), Box(40, 40)).Align(Alignment.TopLeft),
      new RectangleF(0, 0, 30, 20), new RectangleF(110, 0, 100, 50), new RectangleF(0, 60, 40, 40));

  [Fact]
  public void PaddingSurroundsTheContent()
    => Check(() => Compose.Stack(Fill())
      .Style(new Style { Background = Fill.Color(0), Padding = new Padding(1, 2, 3, 4) }).Width(100)
      .Height(50), new RectangleF(0, 0, 100, 50), new RectangleF(1, 2, 96, 44));

  [Fact]
  public void MeasuresFollowTheHeightOfTheWindow() {
    var screen = new TestScreen(() => Compose.Column(5, Box(100, 50), Box(10, 10)).Align(Alignment.TopRight));
    screen.Draw();
    screen.Resize(1000, 2160);
    Assert.Equal([new RectangleF(800, 0, 200, 100), new RectangleF(800, 110, 20, 20)], screen.GetAreas());
  }

  [Fact]
  public void RoundingLeavesNoSpaceBetweenNeighbors() {
    var areas = new TestScreen(() => Compose.Row([.. Enumerable.Range(0, 7).Select(_ => Fill().Grow())])).GetAreas();
    Assert.Equal(1920, areas[^1].Right);
    Assert.All(areas.Zip(areas.Skip(1)), pair => Assert.Equal(pair.First.Right, pair.Second.Left));
  }

  [Fact]
  public void WhatDoesNotFitStaysVisible()
    => Check(() => Compose.Column(Box(3000, 2000), Fill().Grow(), Box(10, 10)), new RectangleF(0, 0, 3000, 2000));

  [Fact]
  public void TextUsesMoreLinesInLessSpace() {
    var text = new Text("um dois três quatro cinco seis sete oito nove dez");
    Assert.Single(text.GetLines(1000));
    var lines = text.GetLines(200);
    Assert.InRange(lines.Length, 2, 5);
    Assert.All(lines, line => Assert.InRange(line.Right, 0, 200));
    // The box around the text is as tall as its lines.
    Assert.Equal(MathF.Ceiling(lines.Length * text.LineHeight), text.Height);
  }

  [Fact]
  public void TextKeepsItsLineBreaks() {
    var text = new Text("a\n\nb");
    var lines = text.GetLines(1000);
    Assert.Equal(2, lines.Length);
    Assert.Equal(MathF.Ceiling(3 * text.LineHeight), text.Height);
  }

  [Fact]
  public void GrowingTextLeavesRoomForItsNeighbors() {
    var areas = new TestScreen(() => Compose.Row(
      Compose.Stack(Compose.Text(new string('a', 300))).Style(new Style { Background = Fill.Color(0) })
        .Grow(), Box(500, 10))).GetAreas();
    Assert.Equal(1420, areas[0].Width);
    Assert.Equal(1420, areas[^1].X);
  }

  [Theory]
  [InlineData(null, null, 2, 1)]
  [InlineData(100f, null, 100, 50)]
  [InlineData(null, 100f, 200, 100)]
  public void ImagesKeepTheirProportion(float? width, float? height, float expectedWidth, float expectedHeight)
    => Assert.Equal([new RectangleF(0, 0, expectedWidth, expectedHeight)], new TestScreen(() =>
    {
      var image = Compose.Image(_image).Align(Alignment.TopLeft);
      if (width is { } fixedWidth) { image.Width(fixedWidth); }

      return height is { } fixedHeight ? image.Height(fixedHeight) : image;
    }, _image).GetAreas());

  [Fact]
  public void ImagesStayInTheMiddleOfALargerSpace()
    => Assert.Equal([new RectangleF(50, 0, 200, 100)],
      new TestScreen(() => Compose.Image(_image).Width(300).Height(100), _image).GetAreas());

  private static void Check(Func<Element> compose, params RectangleF[] expected)
    => Assert.Equal(expected, new TestScreen(compose).GetAreas());

  /// <summary>Text over a background, in a column of a given width.</summary>
  private sealed class Text(string text) {
    internal float Height { get; private set; }

    internal float LineHeight { get; private set; }

    /// <summary>Area of the characters of each line.</summary>
    internal RectangleF[] GetLines(float width) {
      var screen = new TestScreen(() => Compose.Stack(Compose.Text(text))
        .Style(new Style { Background = Fill.Color(0) }).MaximumWidth(width).Align(Alignment.TopLeft));
      var areas = screen.GetAreas();
      LineHeight = screen.Atlas.GetFont(Face).LineHeight;
      Height = areas[0].Height;
      return [
        .. areas.Skip(1).GroupBy(area => (int)((area.Y + area.Height / 2) / LineHeight))
          .Select(line => line.Aggregate(RectangleF.Union))
      ];
    }
  }
}
