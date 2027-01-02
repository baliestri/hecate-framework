// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Assets;

/// <summary>An asset that a function of the game loads.</summary>
/// <param name="asset">What the game receives. It only knows the value when the whole set is loaded.</param>
/// <param name="load">Returns the value from the name.</param>
/// <param name="release">Releases a value of the set, or null when the value is not of the set.</param>
internal sealed class PendingFunction<T>(
  Asset<T> asset,
  Func<string, CancellationToken, ValueTask<T>> load,
  Func<T, ValueTask>? release
) : IPendingAsset {
  private bool _hasValue;
  private T? _value;

  public string Path => asset.Path;

  public async Task LoadAsync(Func<string, CancellationToken, ValueTask<byte[]>> read, CancellationToken cancellation) {
    // The value is kept before anything else, so that it is released even when it arrives after a cancellation.
    _value = await load(Path, cancellation).ConfigureAwait(true);
    _hasValue = true;
    await Task.Yield();
  }

  public async ValueTask ReleaseAsync() {
    if (release is null ||
        !_hasValue) { return; }

    // The function that failed, or the previous release, may have ended in the thread of the window.
    await Task.Yield();
    await release(_value!).ConfigureAwait(true);
  }

  public void Finish(bool isLoaded) {
    if (isLoaded) { asset.Finish(_value!); }
  }
}
