// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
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

  /// <summary>Follows a signal and changes it when the player changes the element.</summary>
  public static TwoWayBinding<T> TwoWay<T>(Signal<T> signal) {
    ArgumentNullException.ThrowIfNull(signal);
    return new TwoWayBinding<T>(OneWay(signal), value => signal.Value = value);
  }

  /// <summary>Follows what a function reads from signals, and gives another one what the player changes.</summary>
  /// <param name="read">Returns the value to show. It must read at least one signal.</param>
  /// <param name="write">Keeps the new value, or something else. The element shows what is read after it.</param>
  public static TwoWayBinding<T> TwoWay<T>(Func<T> read, Action<T> write) {
    ArgumentNullException.ThrowIfNull(write);
    return new TwoWayBinding<T>(OneWay(read), write);
  }

  /// <summary>Reads in every update, for state that has no signals.</summary>
  public static Binding<T> EachFrame<T>(Func<T> read) {
    ArgumentNullException.ThrowIfNull(read);
    return new Binding<T>(BindingKind.EachFrame, read);
  }

  /// <summary>
  ///   Reads in every update, for state that has no signals, and gives another function what the player changes.
  /// </summary>
  /// <param name="read">Returns the value to show.</param>
  /// <param name="write">Keeps the new value, or something else. The element shows what is read after it.</param>
  public static TwoWayBinding<T> EachFrame<T>(Func<T> read, Action<T> write) {
    ArgumentNullException.ThrowIfNull(write);
    return new TwoWayBinding<T>(EachFrame(read), write);
  }
}
