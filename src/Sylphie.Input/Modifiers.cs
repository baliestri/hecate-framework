// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>Keys that change the meaning of others. Either side of the keyboard counts.</summary>
[Flags]
public enum Modifiers {
  /// <summary>No modifier.</summary>
  None = 0,

  /// <summary>Either Ctrl.</summary>
  Control = 1,

  /// <summary>Either Shift.</summary>
  Shift = 2,

  /// <summary>The left Alt. The right one is AltGr, which types characters.</summary>
  Alt = 4
}
