// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.UI;

namespace Prototype.Interface;

/// <summary>One sample of each way to place elements, beside a list that is longer than its space.</summary>
/// <param name="random">Chooses the shapes and the order of the list.</param>
public sealed class LayoutPage(Random random) {
  private const float LIST_WIDTH = 520;
  private const float PICTURE = 56;

  /// <summary>Rows of the list.</summary>
  public ShapeList List { get; } = new(random);

  /// <summary>Composes the page.</summary>
  public Element ComposePage()
    => Compose.Row(32, ComposeSamples().Grow(), ComposeList().Width(LIST_WIDTH));

  private static Element ComposeSamples()
    => Compose.Column(12, Compose.Text("Layout").Style(ShowcaseTheme.Title),
      ComposeSample("Row, with a spacer before the last one",
        Compose.Row(8, ComposePicture(Shape.Circle), ComposePicture(Shape.Square), Compose.Spacer(),
          ComposePicture(Shape.Star))),
      ComposeSample("Row, where the second one grows twice as much as the first",
        Compose.Row(8, Compose.Text("1").Style(ShowcaseTheme.Note).Grow(),
          Compose.Text("2").Style(ShowcaseTheme.Note).Grow(2))),
      ComposeSample("Grid of four columns",
        Compose.Grid(4, 8, Enumerable.Range(0, 8).Select(index => ComposePicture((Shape)(index % 6))))),
      ComposeSample("Stack, with one alignment for each",
        Compose.Stack(ComposePicture(Shape.Triangle).Align(Alignment.TopLeft),
          ComposePicture(Shape.Diamond).Align(Alignment.Center),
          ComposePicture(Shape.Hexagon).Align(Alignment.BottomRight)).Height(150)));

  private static Element ComposeSample(string name, Element sample)
    => Compose.Column(6, Compose.Text(name).Style(ShowcaseTheme.Caption),
      Compose.Stack(sample).Style(ShowcaseTheme.Well));

  private static Element ComposePicture(Shape shape)
    => Compose.Image(ShapePictures.Get(shape)).Width(PICTURE).Height(PICTURE);

  private Element ComposeList()
    => Compose.Column(12,
      Compose.Row(12, Compose.Button("Add", List.Add).Style(ShowcaseTheme.Button),
        Compose.Button("Shuffle", List.Shuffle).Style(ShowcaseTheme.Button)),
      Compose.Text("Press a row to raise it. Delete or Y removes it").Style(ShowcaseTheme.Caption),
      Compose.Scroll(
        Compose.Column(8, Compose.ForEach(() => List.Items, item => item.Number, ComposeRow)).Style(ShowcaseTheme.Well),
        ShowcaseTheme.Scroll).Grow());

  private Element ComposeRow(ShapeItem item)
    => Compose.Button(Compose.Row(16, Compose.Image(ShapePictures.Get(item.Shape)).Width(36).Height(36),
          Compose.Text(item.Shape.ToString()).Grow().Align(Alignment.Left),
          Compose.Text(item.Number.ToString(CultureInfo.InvariantCulture)).Style(ShowcaseTheme.Caption)
            .Align(Alignment.Right)),
        () => List.Raise(item)).Style(ShowcaseTheme.Button).On(ShowcaseActions.Remove, () => List.Remove(item))
      .Move(ShowcaseTheme.Rearrange).Transition(ShowcaseTheme.Fade);
}
