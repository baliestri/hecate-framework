// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Core;

/// <summary>State that tells who reads it when it changes.</summary>
/// <remarks>It belongs to one thread: the one of the <see cref="SignalWatcher" /> that reads it.</remarks>
public abstract class SignalSource {
  private readonly List<SignalWatcher> _watchers = [];

  private protected SignalSource() { }

  internal int WatcherCount => _watchers.Count;

  internal void Add(SignalWatcher watcher)
    => _watchers.Add(watcher);

  internal void Remove(SignalWatcher watcher)
    => _watchers.Remove(watcher);

  /// <summary>Makes the current watcher, if there is one, depend on this state.</summary>
  private protected void Track()
    => SignalWatcher.Current?.Track(this);

  /// <summary>Call before a change. Something that is reading cannot write, which could never end.</summary>
  private protected void VerifyWrite() {
    if (SignalWatcher.Current is not null) {
      throw new InvalidOperationException("A signal cannot change while something that depends on signals is read.");
    }

    if (_watchers.Count > 0) { _watchers[0].VerifyThread(); }
  }

  private protected void Notify() {
    for (var index = _watchers.Count - 1; index >= 0; index--) _watchers[index].Invalidate();
  }
}
