// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class ImageRegistryTests {
  private readonly RenderFrame _frame = new();
  private readonly ImageRegistry<string> _registry = new();

  [Fact]
  public void ANumberNeverComesBack() {
    var first = _registry.Add("first");
    Assert.Equal("first", _registry[first]);
    Assert.Equal("first", _registry.Remove(first));
    Assert.NotEqual(first, _registry.Add("second"));
    var error = Assert.Throws<ArgumentException>(() => _registry.Remove(first));
    Assert.Contains("image 0:", error.Message, StringComparison.Ordinal);
  }

  [Fact]
  public void AcceptsAFrameWithImagesThatExistAndWithoutThem() {
    Show(null);
    Show(_registry.Add("image"));
    _registry.Verify(_frame);
  }

  [Fact]
  public void RefusesAFrameWithAnImageThatWasRemoved() {
    var (image, other) = (_registry.Add("image"), _registry.Add("other"));
    foreach (var shown in new[] { other, other, image, other }) Show(shown);

    _registry.Verify(_frame);
    _registry.Remove(image);
    var error = Assert.Throws<ArgumentException>(() => _registry.Verify(_frame));
    Assert.Contains("image 0,", error.Message, StringComparison.Ordinal);
    _frame.Clear();
    _registry.Verify(_frame);
  }

  [Fact]
  public void KnowsWhichImagesExist() {
    var image = _registry.Add("image");
    Assert.True(_registry.Contains(image));
    _registry.Verify(image, "mesh");
    _registry.Remove(image);
    Assert.False(_registry.Contains(image));
    var error = Assert.Throws<ArgumentException>("mesh", () => _registry.Verify(image, "mesh"));
    Assert.Contains("image 0", error.Message, StringComparison.Ordinal);
  }

  private void Show(ImageId? image)
    => _frame.AddBillboard(new Billboard(default, Vector2.One, Vector4.One) { Image = image });
}
