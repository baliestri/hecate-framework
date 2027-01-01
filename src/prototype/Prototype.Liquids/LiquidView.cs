// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Liquids;

/// <summary>Cameras of the showcase.</summary>
public enum LiquidView {
  /// <summary>The one without perspective.</summary>
  Orbit,

  /// <summary>The one with perspective.</summary>
  Perspective,

  /// <summary>One with perspective that is close to the ground, where the water reflects the most.</summary>
  Low
}
