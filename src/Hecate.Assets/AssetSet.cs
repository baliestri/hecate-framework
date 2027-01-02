// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Hecate.Assets;

/// <summary>Assets that are loaded together while the game goes on. Each set loads once.</summary>
/// <remarks>
///   It needs no <c>Dispose</c>. When it fails or is cancelled, it releases the values that are its own before the end.
///   After loading, it no longer refers to its assets, which belong to the game.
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
  ///   Part of the assets that are ready, from 0 to 1. It never goes back, and it stops where it is when loading fails
  ///   or is cancelled. Every asset counts the same, so it does not tell how much time is left.
  /// </summary>
  public float Progress => _progress;

  /// <summary>
  ///   What went wrong while the set released its values, each one with the name of its asset. It is empty until the task
  ///   of <see cref="LoadAsync(CancellationToken)" /> ends, and these errors never take the place of the one of the task.
  /// </summary>
  public IReadOnlyList<Exception> ReleaseErrors { get; private set; } = [];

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

  /// <summary>Adds an asset that a function loads, and that the set never releases.</summary>
  /// <remarks>It only adds the asset. The function runs when the set loads.</remarks>
  /// <param name="name">Name of the asset, for the function and for the message of an error.</param>
  /// <param name="load">
  ///   Returns the asset from its name. It starts outside the thread of the window, unless the program has only one, and
  ///   should stop when the token is cancelled. What it created before an error or a cancellation is its own to release.
  /// </param>
  /// <returns>
  ///   The asset. When the set fails or is cancelled, a value that was ready is only forgotten: use it for managed memory,
  ///   and for what belongs to something else, such as a cache.
  /// </returns>
  /// <exception cref="InvalidOperationException">The set already started to load.</exception>
  public Asset<T> AddAsync<T>(string name, Func<string, CancellationToken, ValueTask<T>> load)
    => AddFunction(name, load, null);

  /// <summary>Adds an asset that a function loads, and that belongs to the set until all of it is loaded.</summary>
  /// <inheritdoc cref="AddAsync{T}(string, Func{string, CancellationToken, ValueTask{T}})" />
  /// <param name="name">Name of the asset, for the function and for the message of an error.</param>
  /// <param name="load">Returns the asset from its name.</param>
  /// <param name="release">
  ///   Releases the value when the set fails or is cancelled, once, outside the thread of the window. It is not called
  ///   after a success, when the value belongs to the game.
  /// </param>
  /// <returns>The asset.</returns>
  public Asset<T> AddAsync<T>(string name, Func<string, CancellationToken, ValueTask<T>> load, Action<T> release) {
    ArgumentNullException.ThrowIfNull(release);
    return AddFunction(name, load, value =>
    {
      release(value);
      return ValueTask.CompletedTask;
    });
  }

  /// <inheritdoc cref="AddAsync{T}(string, Func{string, CancellationToken, ValueTask{T}}, Action{T})" />
  public Asset<T> AddAsync<T>(string name, Func<string, CancellationToken, ValueTask<T>> load,
    Func<T, ValueTask> release) {
    ArgumentNullException.ThrowIfNull(release);
    return AddFunction(name, load, release);
  }

  /// <summary>Starts to load, one asset at a time, and goes on by itself.</summary>
  /// <remarks>
  ///   The task ends after the work in progress stops, even when it is cancelled, and after the values of the set are
  ///   released, from the last one to the first. What fails there is in <see cref="ReleaseErrors" />. In the loop of a game,
  ///   look at <see cref="Task.IsCompleted" /> in each frame: what comes after an <c>await</c> could run in another
  ///   thread.
  /// </remarks>
  /// <param name="cancellationToken">Cancels what is left.</param>
  /// <returns>A task that fails with <see cref="AssetException" /> when an asset cannot be loaded.</returns>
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

  private Asset<T> AddFunction<T>(string name, Func<string, CancellationToken, ValueTask<T>> load,
    Func<T, ValueTask>? release) {
    ArgumentException.ThrowIfNullOrWhiteSpace(name);
    ArgumentNullException.ThrowIfNull(load);
    VerifyNotStarted();
    var asset = new Asset<T>(name);
    _assets.Add(new PendingFunction<T>(asset, load, release));
    return asset;
  }

  private async Task RunAsync(CancellationToken cancellation) {
    var isLoaded = false;
    try {
      for (var index = 0; index < _assets.Count; index++) {
        var asset = _assets[index];
        cancellation.ThrowIfCancellationRequested();
        try { await asset.LoadAsync(_read, cancellation).ConfigureAwait(true); }
        catch (Exception error) when (IsFailure(error, cancellation)) {
          throw new AssetException($"Cannot load '{asset.Path}': {error.Message}", error);
        }

        cancellation.ThrowIfCancellationRequested();
        if (index < _assets.Count - 1) { _progress = (index + 1f) / _assets.Count; }
      }

      isLoaded = true;
    }
    finally {
      if (!isLoaded) { ReleaseErrors = await ReleaseAsync().ConfigureAwait(true); }

      foreach (var asset in _assets) asset.Finish(isLoaded);

      _assets.Clear();
      if (isLoaded) { _progress = 1; }
    }
  }

  /// <summary>Releases what belongs to the set, and returns what went wrong.</summary>
  private async Task<IReadOnlyList<Exception>> ReleaseAsync() {
    List<Exception> errors = [];
    for (var index = _assets.Count - 1; index >= 0; index--) {
      var asset = _assets[index];
      try { await asset.ReleaseAsync().ConfigureAwait(true); }
      catch (Exception error) {
        errors.Add(new AssetException($"Cannot release '{asset.Path}': {error.Message}", error));
      }
    }

    return errors;
  }

  /// <summary>Tells whether an error still needs the name of the asset.</summary>
  private static bool IsFailure(Exception error, CancellationToken cancellation)
    => error is not (AssetException or OutOfMemoryException) &&
       !(error is OperationCanceledException && cancellation.IsCancellationRequested);

  private static ValueTask<byte[]> ReadFileAsync(string path, CancellationToken cancellation)
    => new(File.ReadAllBytesAsync(path, cancellation));

  private void VerifyNotStarted() {
    if (_hasStarted) { throw new InvalidOperationException("The set already started to load. Use another one."); }
  }
}
