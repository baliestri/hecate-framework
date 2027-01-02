// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Assets;

/// <summary>An asset that a set still has to load, whatever its type.</summary>
internal interface IPendingAsset {
  string Path { get; }

  /// <summary>Prepares the value, and leaves the thread that delivered it.</summary>
  /// <param name="read">How the set reads a file.</param>
  /// <param name="cancellation">Cancels the work.</param>
  Task LoadAsync(Func<string, CancellationToken, ValueTask<byte[]>> read, CancellationToken cancellation);

  /// <summary>Releases the value, if it is ready and belongs to the set.</summary>
  ValueTask ReleaseAsync();

  /// <summary>Makes the value available, or forgets it when the set was not loaded.</summary>
  void Finish(bool isLoaded);
}
