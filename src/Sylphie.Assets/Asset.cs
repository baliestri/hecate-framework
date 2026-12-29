// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

/// <summary>One file of an <see cref="AssetSet" />.</summary>
/// <typeparam name="T">What the file becomes.</typeparam>
public sealed class Asset<T> : IPendingAsset {
  private Func<byte[], string, T>? _decode;
  private volatile bool _isReady;
  private T? _value;

  internal Asset(string path, Func<byte[], string, T> decode)
    => (Path, _decode) = (path, decode);

  /// <summary>Content of the file.</summary>
  /// <exception cref="InvalidOperationException">
  ///   The set is still loading, failed, or was cancelled. One file is not available before all of them.
  /// </exception>
  public T Value => _isReady ? _value! : throw new InvalidOperationException($"The set of '{Path}' is not loaded.");

  /// <summary>Path given to the set.</summary>
  public string Path { get; }

  void IPendingAsset.Decode(byte[] content)
    => _value = _decode!(content, Path);

  void IPendingAsset.Finish(bool isLoaded) {
    _decode = null;
    if (!isLoaded) { _value = default; }

    _isReady = isLoaded;
  }
}
