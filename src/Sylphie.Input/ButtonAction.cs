// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>Action that starts and ends, such as opening a menu or running.</summary>
public sealed class ButtonAction : InputAction {
  internal ButtonAction(ActionMap map, string name, ButtonBinding[] defaults) : base(map, name)
    => Defaults = defaults;

  /// <summary>Bindings before the player changes them.</summary>
  public IReadOnlyList<ButtonBinding> Defaults { get; }
}
