// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using Sylphie.Assets;
using Sylphie.UI;

namespace Sylphie.Tests.UI;

public sealed class AtlasPackerTests {
  [Fact]
  public void ImagesDoNotOverlapAndHaveRoomForTheirEdges() {
    (string, ImageData)[] parts = [
      .. new[] { (30, 10), (20, 40), (50, 20), (60, 5) }.Select(size =>
        ("", new ImageData(size.Item1, size.Item2, [])))
    ];
    var places = AtlasPacker.Pack(parts, 100, out var missing);
    Assert.Null(missing);
    var areas = places.Zip(parts,
      (place, part) => new Rectangle(place.X - 1, place.Y - 1, part.Item2.Width + 2, part.Item2.Height + 2)).ToArray();
    Assert.All(areas, area => Assert.True(new Rectangle(0, 0, 100, 100).Contains(area)));
    Assert.All(areas.Index(),
      first => Assert.DoesNotContain(areas.Skip(first.Index + 1), second => second.IntersectsWith(first.Item)));
  }

  [Theory]
  [InlineData(99, 10)]
  [InlineData(10, 99)]
  public void NamesWhatDoesNotFit(int width, int height) {
    AtlasPacker.Pack([("small", new ImageData(1, 1, [])), ("large", new ImageData(width, height, []))], 100,
      out var missing);
    Assert.Equal("large", missing);
  }

  [Fact]
  public void EdgesRepeatTheOuterPixels() {
    var pixels = new byte[4 * 4 * 4];
    AtlasPacker.Copy(new ImageData(2, 1, [1, 1, 1, 1, 2, 2, 2, 2]), pixels, 4, new Point(1, 1));
    byte[] row = [1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 2, 2];
    Assert.Equal([.. row, .. row, .. row, .. new byte[16]], pixels);
  }
}
