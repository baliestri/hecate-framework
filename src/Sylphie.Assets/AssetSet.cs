// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Assets;

/// <summary>Files that are read and decoded together while the game goes on. Each set loads once.</summary>
/// <remarks>
///   It needs no <c>Dispose</c>, because it only has managed memory. After loading, it no longer refers to its assets.
/// </remarks>
public sealed class AssetSet {
  private readonly List<IPendingAsset> _assets = [];
  private readonly Func<string, CancellationToken, ValueTask<byte[]>> _read;
  private bool _hasStarted;
  private volatile float _progress;

  /// <summary>Creates an empty set.</summary>
  /// <param name="read">
  ///   Returns the whole content of a file from its path, or null to read from the disk. It should stop when the token
  ///   is cancelled, and it can be called from any thread.
  /// </param>
  public AssetSet(Func<string, CancellationToken, ValueTask<byte[]>>? read = null)
    => _read = read ?? ReadFileAsync;

  /// <summary>
  ///   Part of the files that are ready, from 0 to 1. It never goes back, and it stops where it is when loading fails
  ///   or is cancelled. Every file counts the same, so it does not tell how much time is left.
  /// </summary>
  public float Progress => _progress;

  /// <summary>Adds a file.</summary>
  /// <param name="path">Path of the file.</param>
  /// <param name="decode">
  ///   Turns the content of the file, and its path for the message of an error, into what the game uses, such as
  ///   <see cref="ModelLoader.Read" />. It runs outside the thread of the window and must not change the content.
  /// </param>
  /// <exception cref="InvalidOperationException">The set already started to load.</exception>
  public Asset<T> Add<T>(string path, Func<byte[], string, T> decode) {
    ArgumentException.ThrowIfNullOrWhiteSpace(path);
    ArgumentNullException.ThrowIfNull(decode);
    VerifyNotStarted();
    var asset = new Asset<T>(path, decode);
    _assets.Add(asset);
    return asset;
  }

  /// <summary>Starts to load, one file at a time, and goes on by itself.</summary>
  /// <remarks>
  ///   The task ends after the work in progress stops, even when it is cancelled. In the loop of a game, look at
  ///   <see cref="Task.IsCompleted" /> in each frame: what comes after an <c>await</c> could run in another thread.
  /// </remarks>
  /// <param name="cancellationToken">Cancels what is left.</param>
  /// <returns>A task that fails with <see cref="AssetException" /> when a file is missing or damaged.</returns>
  /// <exception cref="InvalidOperationException">The set already started to load.</exception>
  public Task LoadAsync(CancellationToken cancellationToken = default)
    => LoadAsync(TaskScheduler.Default, cancellationToken);

  /// <summary>Loads with a scheduler, which can have a single thread.</summary>
  internal Task LoadAsync(TaskScheduler scheduler, CancellationToken cancellationToken) {
    VerifyNotStarted();
    _hasStarted = true;
    // The token is not given to the scheduler, so that the end always goes through RunAsync.
    return Task.Factory.StartNew(() => RunAsync(cancellationToken), CancellationToken.None,
      TaskCreationOptions.DenyChildAttach, scheduler).Unwrap();
  }

  private async Task RunAsync(CancellationToken cancellation) {
    var isLoaded = false;
    try {
      for (var index = 0; index < _assets.Count; index++) {
        await LoadAsync(_assets[index], cancellation).ConfigureAwait(true);
        if (index < _assets.Count - 1) { _progress = (index + 1f) / _assets.Count; }
      }

      isLoaded = true;
    }
    finally {
      foreach (var asset in _assets) asset.Finish(isLoaded);

      _assets.Clear();
      if (isLoaded) { _progress = 1; }
    }
  }

  private async Task LoadAsync(IPendingAsset asset, CancellationToken cancellation) {
    cancellation.ThrowIfCancellationRequested();
    try {
      var content = await _read(asset.Path, cancellation).ConfigureAwait(true);
      // Leaves the thread that delivered the content. With a single one, this lets a frame run between two files, even
      // when the content was already there.
      await Task.Yield();
      cancellation.ThrowIfCancellationRequested();
      asset.Decode(content);
    }
    catch (Exception error) when (IsFailure(error, cancellation)) {
      throw new AssetException($"Cannot load '{asset.Path}': {error.Message}", error);
    }

    cancellation.ThrowIfCancellationRequested();
  }

  /// <summary>Tells whether an error still needs the path of the file.</summary>
  private static bool IsFailure(Exception error, CancellationToken cancellation)
    => error is not (AssetException or OutOfMemoryException) &&
       !(error is OperationCanceledException && cancellation.IsCancellationRequested);

  private static ValueTask<byte[]> ReadFileAsync(string path, CancellationToken cancellation)
    => new(File.ReadAllBytesAsync(path, cancellation));

  private void VerifyNotStarted() {
    if (_hasStarted) { throw new InvalidOperationException("The set already started to load. Use another one."); }
  }
}
