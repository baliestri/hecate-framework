// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Core;

/// <summary>Value that tells who reads it when it changes.</summary>
/// <param name="value">First value.</param>
/// <typeparam name="T">Type of the value. Changes inside an object are not noticed, only another value.</typeparam>
public sealed class Signal<T>(T value) : SignalSource {
  /// <summary>Current value. Setting an equal one does nothing.</summary>
  /// <exception cref="InvalidOperationException">It was set while something that depends on signals was read.</exception>
  public T Value {
    get
    {
      Track();
      return field;
    }
    set
    {
      VerifyWrite();
      if (EqualityComparer<T>.Default.Equals(field, value)) { return; }

      field = value;
      Notify();
    }
  } = value;
}
