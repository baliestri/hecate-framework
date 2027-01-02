// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Liquids;

/// <summary>Effects of the renderer that also change the color of a liquid.</summary>
[Flags]
public enum LiquidEffects {
  /// <summary>None of them.</summary>
  None = 0,

  /// <summary>Beams of light in the air.</summary>
  Air = 1,

  /// <summary>Blur of what is far from the focus.</summary>
  Focus = 2,

  /// <summary>Both.</summary>
  All = Air | Focus
}
