// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Value that an element shows and also changes. Made by <see cref="Bind" />.</summary>
/// <typeparam name="T">Type of the value.</typeparam>
public sealed class TwoWayBinding<T> {
  internal TwoWayBinding(Binding<T> source, Action<T> write)
    => (Source, Write) = (source, write);

  internal Binding<T> Source { get; }

  internal Action<T> Write { get; }
}
