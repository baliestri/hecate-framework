// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Graphics;

namespace Prototype.Effects.Tests;

public sealed class ShapePanelTests {
  [Fact]
  public void GoesThroughTheShapesAndComesBack() {
    var shown = new List<BlurShape> { BlurShape.Disc };
    for (var press = 0; press < 6; press++) shown.Add(ShapePanel.GetNext(shown[^1]));

    Assert.Equal([0, 3, 4, 5, 6, 8, 0], shown.Select(shape => shape.Sides));
  }

  /// <summary>One of the command line is not in the list.</summary>
  [Fact]
  public void GoesToTheDiscAfterAnotherOne()
    => Assert.Equal(BlurShape.Disc, ShapePanel.GetNext(new BlurShape(6, 1)));

  [Fact]
  public void SaysTheSidesAndTheRotation() {
    Assert.Equal(["Blur: 6 sides"], ShapePanel.Describe(new BlurShape(6)));
    Assert.Equal(["Blur: 5 sides, turned -22.5°"],
      ShapePanel.Describe(new BlurShape(5, float.DegreesToRadians(-22.5f))));
  }

  /// <summary>So that a capture with the disc has nothing over the scene that it did not have before.</summary>
  [Fact]
  public void SaysNothingAboutTheDisc()
    => Assert.Empty(ShapePanel.Describe(BlurShape.Disc));
}
