// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>Action that changes a value little by little, such as the zoom.</summary>
public sealed class AxisAction : InputAction {
  internal AxisAction(ActionMap map, string name, AxisBinding[] defaults) : base(map, name)
    => Defaults = defaults;

  /// <summary>Bindings before the game changes them.</summary>
  public IReadOnlyList<AxisBinding> Defaults { get; }
}
