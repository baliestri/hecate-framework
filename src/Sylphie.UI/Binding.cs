// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>Value of an element, which may follow the state of the game. Made by <see cref="Bind" />.</summary>
/// <typeparam name="T">Type of the value. A plain value of this type is also accepted.</typeparam>
public sealed class Binding<T> {
  internal Binding(BindingKind kind, Func<T> read)
    => (Kind, Read) = (kind, read);

  internal BindingKind Kind { get; }

  internal Func<T> Read { get; }

  /// <summary>Uses a value that never changes.</summary>
  public static implicit operator Binding<T>(T value)
    => new(BindingKind.Fixed, () => value);
}
