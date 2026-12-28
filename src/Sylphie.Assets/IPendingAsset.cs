// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

/// <summary>A file that a set still has to load, whatever its type.</summary>
internal interface IPendingAsset {
  string Path { get; }

  void Decode(byte[] content);

  /// <summary>Makes the value available, or forgets it when the set was not loaded.</summary>
  void Finish(bool isLoaded);
}
