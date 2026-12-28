// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>Controllers whose buttons have the same names and symbols, whatever the model.</summary>
public enum GamepadFamily {
  /// <summary>A brand that is not known, or no controller.</summary>
  Generic,

  /// <summary>Has A at the bottom. In the X-input mode, controllers of any brand say that they are of this one.</summary>
  Xbox,

  /// <summary>Has the cross at the bottom.</summary>
  PlayStation,

  /// <summary>Has B at the bottom.</summary>
  Nintendo
}
