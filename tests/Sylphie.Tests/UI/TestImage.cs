// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.UI;

namespace Sylphie.Tests.UI;

/// <summary>Image of two pixels: red, and a half transparent (200, 100, 0).</summary>
internal static class TestImage {
  private const string PNG =
    "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAYAAAD0In+KAAAAEUlEQVR42mP4z8Dw/0QKQwMAEcgDq2RPKUAAAAAA" +
    "SUVORK5CYII=";

  /// <summary>Writes the image to a temporary file, which the caller deletes.</summary>
  internal static ImageFile Create() {
    var path = Path.GetTempFileName();
    File.WriteAllBytes(path, Convert.FromBase64String(PNG));
    return new ImageFile(path);
  }
}
