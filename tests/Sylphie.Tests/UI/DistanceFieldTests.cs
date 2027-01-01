// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Assets;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class DistanceFieldTests {
  private const int MARGIN = 6;
  private const int SAMPLES = 16;

  [Theory]
  [InlineData(0)]
  [InlineData(0.25f)]
  [InlineData(0.5f)]
  [InlineData(0.75f)]
  public void AnEdgeInsideAPixelCounts(float coverage) {
    // Two solid columns, and a third one of which only a part belongs to the shape.
    var image = Create(3, 4, (x, _) => x < 2 ? 1 : coverage);
    var distances = DistanceField.Measure(image, new Rectangle(0, 0, 3, 4), MARGIN);
    for (var x = 3; x < 3 + MARGIN; x++)
      Assert.Equal(x + 0.5f - 2 - coverage, Get(distances, 3, x, 2), 0.01f);
  }

  [Fact]
  public void DistancesMatchTheOnesOfACircle() {
    const int SIZE = 21;
    const float RADIUS = 8.3f;
    var center = new Vector2(10.4f, 10.7f);
    AssertNear(Create(SIZE, SIZE, (x, y) => Cover(x, y, point => Vector2.Distance(point, center) < RADIUS)), SIZE,
      point => Vector2.Distance(point, center) - RADIUS, 0.2f);
  }

  [Fact]
  public void DistancesMatchTheOnesOfASlope() {
    const int SIZE = 24;
    var normal = Vector2.Normalize(new Vector2(2, 1));
    var image = Create(SIZE, SIZE, (x, y) => Cover(x, y, point => Vector2.Dot(point, normal) < 12));
    var distances = DistanceField.Measure(image, new Rectangle(0, 0, SIZE, SIZE), 0);
    for (var y = 8; y < 16; y++)
      for (var x = 0; x < SIZE; x++) {
        var expected = Vector2.Dot(new Vector2(x + 0.5f, y + 0.5f), normal) - 12;
        if (expected is > 0.5f and < 5) { Assert.Equal(expected, distances[y * SIZE + x], 0.2f); }
      }
  }

  [Fact]
  public void OnlyTheGivenPartOfTheImageCounts() {
    var image = Create(8, 4, (x, _) => x < 4 ? 1 : 0);
    var distances = DistanceField.Measure(image, new Rectangle(4, 0, 4, 4), 1);
    Assert.All(distances, distance => Assert.True(distance > 100));
  }

  [Fact]
  public void TheImageGoesFromTheInsideToTheLimit() {
    var image = Create(4, 4, (_, _) => 1);
    var drawn = DistanceField.Draw(image, new Rectangle(0, 0, 4, 4), 4, 8);
    Assert.Equal((12, 12), (drawn.Width, drawn.Height));
    var row = Enumerable.Range(0, 12).Select(x => drawn.Pixels[(6 * 12 + x) * 4 + 3] / 255f).ToArray();
    // The centers of the pixels outside are at 3.5, 2.5, 1.5, and 0.5 from the edge.
    for (var x = 0; x < 4; x++) Assert.Equal(DistanceField.EDGE - (3.5f - x) / 8, row[x], 0.005f);

    Assert.All(row[4..8], value => Assert.True(value > DistanceField.EDGE));
  }

  private static void AssertNear(ImageData image, int size, Func<Vector2, float> measure, float tolerance) {
    var distances = DistanceField.Measure(image, new Rectangle(0, 0, size, size), MARGIN);
    for (var y = -MARGIN; y < size + MARGIN; y++)
      for (var x = -MARGIN; x < size + MARGIN; x++) {
        var expected = measure(new Vector2(x + 0.5f, y + 0.5f));
        if (expected > 0.5f) { Assert.Equal(expected, Get(distances, size, x, y), tolerance); }
      }
  }

  private static float Get(float[] distances, int width, int x, int y)
    => distances[(y + MARGIN) * (width + MARGIN * 2) + x + MARGIN];

  private static float Cover(int x, int y, Predicate<Vector2> contains) {
    var count = Enumerable.Range(0, SAMPLES * SAMPLES).Count(index =>
    {
      var (row, column) = Math.DivRem(index, SAMPLES);
      return contains(new Vector2(x + (column + 0.5f) / SAMPLES, y + (row + 0.5f) / SAMPLES));
    });
    return (float)count / (SAMPLES * SAMPLES);
  }

  private static ImageData Create(int width, int height, Func<int, int, float> cover) {
    var pixels = new byte[width * height * 4];
    for (var index = 0; index < width * height; index++)
      pixels.AsSpan(index * 4, 4).Fill((byte)MathF.Round(cover(index % width, index / width) * 255));

    return new ImageData(width, height, pixels);
  }
}
