// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>Action with a direction, such as walking.</summary>
public sealed class StickAction : InputAction {
  internal StickAction(ActionMap map, string name, StickBinding[] defaults) : base(map, name)
    => Defaults = defaults;

  /// <summary>Bindings before the game changes them.</summary>
  public IReadOnlyList<StickBinding> Defaults { get; }
}
