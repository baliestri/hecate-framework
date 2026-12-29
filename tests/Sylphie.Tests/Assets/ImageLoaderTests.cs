// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Sylphie.Tests.Assets;

public sealed class ImageLoaderTests : IDisposable {
  /// <summary>Two pixels: red, and a half transparent (200, 100, 0).</summary>
  internal const string PNG =
    "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAYAAAD0In+KAAAAEUlEQVR42mP4z8Dw/0QKQwMAEcgDq2RPKUAAAAAA" +
    "SUVORK5CYII=";

  private readonly string _path = Path.GetTempFileName();

  public void Dispose()
    => File.Delete(_path);

  [Fact]
  public void MultipliesTheColorsByTheAlpha() {
    File.WriteAllBytes(_path, Convert.FromBase64String(PNG));
    var image = ImageLoader.Load(_path);
    Assert.Equal((2, 1), (image.Width, image.Height));
    Assert.Equal<byte>([255, 0, 0, 255, 100, 50, 0, 128], image.Pixels);
  }

  [Theory]
  [InlineData(0)]
  [InlineData(20)]
  [InlineData(50)]
  public void BrokenFilesNameThePath(int length) {
    File.WriteAllBytes(_path, Convert.FromBase64String(PNG)[..length]);
    Assert.Contains(_path, Assert.Throws<AssetException>(() => ImageLoader.Load(_path)).Message,
      StringComparison.Ordinal);
  }

  [Fact]
  public void MissingFilesNameThePath()
    => Assert.Contains("missing.png", Assert.Throws<AssetException>(() => ImageLoader.Load("missing.png")).Message,
      StringComparison.Ordinal);
}
