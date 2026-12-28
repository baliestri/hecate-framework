// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Assets;

namespace Sylphie.Tests.Assets;

public sealed class ModelLoaderTests {
  [Fact]
  public void ErrorsNameTheFile() {
    var missing = Assert.Throws<AssetException>(() => ModelLoader.Load("missing.glb"));
    Assert.Contains("missing.glb", missing.Message, StringComparison.Ordinal);
    var path = Path.GetTempFileName();
    try {
      File.WriteAllText(path, "not a model");
      var invalid = Assert.Throws<AssetException>(() => ModelLoader.Load(path));
      Assert.Contains(path, invalid.Message, StringComparison.Ordinal);
    }
    finally {
      File.Delete(path);
    }
  }
}
