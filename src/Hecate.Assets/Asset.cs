// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Assets;

/// <summary>One asset of an <see cref="AssetSet" />.</summary>
/// <typeparam name="T">Type of the asset.</typeparam>
public sealed class Asset<T> : IPendingAsset {
  private Func<byte[], string, T>? _decode;
  private volatile bool _isReady;
  private T? _value;

  /// <summary>Creates the asset of a file, or of a <see cref="PendingFunction{T}" /> when there is nothing to decode.</summary>
  internal Asset(string path, Func<byte[], string, T>? decode = null)
    => (Path, _decode) = (path, decode);

  /// <summary>What was loaded.</summary>
  /// <exception cref="InvalidOperationException">
  ///   The set is still loading, failed, or was cancelled. One asset is not available before all of them.
  /// </exception>
  public T Value => _isReady ? _value! : throw new InvalidOperationException($"The set of '{Path}' is not loaded.");

  /// <summary>Path or name given to the set.</summary>
  public string Path { get; }

  async Task IPendingAsset.LoadAsync(Func<string, CancellationToken, ValueTask<byte[]>> read,
    CancellationToken cancellation) {
    var content = await read(Path, cancellation).ConfigureAwait(true);
    // Leaves the thread that delivered the content. With a single one, this lets a frame run between two files, even
    // when the content was already there.
    await Task.Yield();
    cancellation.ThrowIfCancellationRequested();
    _value = _decode!(content, Path);
  }

  /// <summary>Does nothing, because what comes from a file only has managed memory.</summary>
  ValueTask IPendingAsset.ReleaseAsync()
    => ValueTask.CompletedTask;

  void IPendingAsset.Finish(bool isLoaded) {
    _decode = null;
    if (!isLoaded) { _value = default; }

    _isReady = isLoaded;
  }

  /// <summary>Makes a value available.</summary>
  internal void Finish(T value) {
    _value = value;
    _isReady = true;
  }
}
