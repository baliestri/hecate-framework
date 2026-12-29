// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;

namespace Sylphie.UI;

internal sealed class BindingSlot<T>(Element owner, Binding<T> binding, Action<T> apply) : Slot(owner) {
  private bool _isStale;
  private T? _value;
  private SignalWatcher? _watcher;

  internal override bool IsEachFrame => binding.Kind == BindingKind.EachFrame;

  internal override void Open(Screen screen) {
    IsOpen = true;
    if (binding.Kind == BindingKind.OneWay) { _watcher = new SignalWatcher(() => screen.Schedule(this)); }

    _value = Read();
    if (_watcher is { HasSources: false }) {
      throw new InvalidOperationException(
        "A OneWay or TwoWay binding read no signal, so it would never change. Use Bind.EachFrame or a plain value.");
    }

    if (IsEachFrame) { screen.AddEachFrame(this); }

    apply(_value);
  }

  internal override void Refresh() {
    var value = Read();
    if (!_isStale &&
        EqualityComparer<T>.Default.Equals(value, _value)) { return; }

    (_value, _isStale) = (value, false);
    apply(value);
  }

  internal override void Forget()
    => _isStale = true;

  internal override void Close() {
    IsOpen = false;
    _watcher?.Dispose();
    _watcher = null;
  }

  private T Read()
    => _watcher is null ? binding.Read() : _watcher.Watch(binding.Read);
}
