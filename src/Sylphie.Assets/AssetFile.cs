// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

/// <summary>Reads files for the loaders.</summary>
internal static class AssetFile {
  /// <summary>Returns the whole content of a file.</summary>
  /// <param name="path">Path of the file.</param>
  /// <param name="kind">What the file should have, for the message of the error.</param>
  /// <exception cref="AssetException">The file cannot be read.</exception>
  internal static byte[] Read(string path, string kind) {
    ArgumentException.ThrowIfNullOrWhiteSpace(path);
    try { return File.ReadAllBytes(path); }
    catch (Exception error) when (error is not OutOfMemoryException) {
      throw new AssetException($"Cannot load {kind} '{path}': {error.Message}", error);
    }
  }
}
