// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Core;

/// <summary>Notes which signals a function reads and tells when one of them changes.</summary>
/// <param name="onChange">
///   Called at most once after each <see cref="Watch{T}" />, inside the change. It should only schedule another one.
/// </param>
public sealed class SignalWatcher(Action onChange) : IDisposable {
  private readonly int _thread = Environment.CurrentManagedThreadId;
  private bool _isWaiting;
  private List<SignalSource> _previous = [];
  private List<SignalSource> _sources = [];

  [field: ThreadStatic]
  internal static SignalWatcher? Current { get; private set; }

  /// <summary>Whether the last function read any signal. Without one, nothing will tell when its result changes.</summary>
  public bool HasSources => _sources.Count > 0;

  /// <summary>Stops watching, so that the signals no longer keep this object alive.</summary>
  public void Dispose() {
    _isWaiting = false;
    foreach (var source in _sources) source.Remove(this);

    _sources.Clear();
  }

  /// <summary>Calls a function and depends on the signals that it reads now, instead of the ones from before.</summary>
  public T Watch<T>(Func<T> read) {
    ArgumentNullException.ThrowIfNull(read);
    VerifyThread();
    (_previous, _sources) = (_sources, _previous);
    var outer = Current;
    Current = this;
    try { return read(); }
    finally {
      Current = outer;
      foreach (var source in _previous)
        if (!_sources.Contains(source)) { source.Remove(this); }

      _previous.Clear();
      _isWaiting = true;
    }
  }

  internal void Track(SignalSource source) {
    if (_sources.Contains(source)) { return; }

    _sources.Add(source);
    if (!_previous.Contains(source)) { source.Add(this); }
  }

  internal void Invalidate() {
    if (!_isWaiting) { return; }

    _isWaiting = false;
    onChange();
  }

  internal void VerifyThread() {
    if (_thread != Environment.CurrentManagedThreadId) {
      throw new InvalidOperationException("Signals must be used on the thread that watches them.");
    }
  }
}
