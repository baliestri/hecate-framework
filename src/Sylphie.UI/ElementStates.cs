// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.UI;

/// <summary>What is happening to an element. Later ones win when they change the same part of a style.</summary>
[Flags]
internal enum ElementStates {
  None = 0,
  Selected = 1,
  Hovered = 2,
  Focused = 4,
  Pressed = 8,
  Disabled = 16,
  Targeted = 32
}
