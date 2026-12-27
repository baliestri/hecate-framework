// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Core;

namespace Sylphie.UI;

/// <summary>Connects the values of elements to the state of the game.</summary>
public static class Bind {
  /// <summary>Reads again when one of the signals read by the function changes. It must read at least one.</summary>
  public static Binding<T> OneWay<T>(Func<T> read) {
    ArgumentNullException.ThrowIfNull(read);
    return new Binding<T>(BindingKind.OneWay, read);
  }

  /// <summary>Follows a signal.</summary>
  public static Binding<T> OneWay<T>(Signal<T> signal) {
    ArgumentNullException.ThrowIfNull(signal);
    return new Binding<T>(BindingKind.OneWay, () => signal.Value);
  }

  /// <summary>Reads in every update, for state that has no signals.</summary>
  public static Binding<T> EachFrame<T>(Func<T> read) {
    ArgumentNullException.ThrowIfNull(read);
    return new Binding<T>(BindingKind.EachFrame, read);
  }
}
