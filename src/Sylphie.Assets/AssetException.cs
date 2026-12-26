// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

public sealed class AssetException : Exception {
  public AssetException() { }

  public AssetException(string message) : base(message) { }

  public AssetException(string message, Exception innerException) : base(message, innerException) { }
}
