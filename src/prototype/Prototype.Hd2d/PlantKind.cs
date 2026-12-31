// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Hd2d;

/// <summary>What a plant is, in the order of the drawings.</summary>
/// <remarks>
///   Trees come in more than one size, because a larger drawing of the same one would have larger pixels.
/// </remarks>
public enum PlantKind {
  /// <summary>A tall tree with a round top.</summary>
  FirstOak,

  /// <summary>A lower and wider tree, whose trunk divides.</summary>
  SecondOak,

  /// <summary>A small tree with a round top.</summary>
  YoungOak,

  /// <summary>A narrow tree with a white trunk and yellow leaves.</summary>
  Birch,

  /// <summary>A tall tree with branches down to the ground.</summary>
  Pine,

  /// <summary>A lower one, which is almost blue.</summary>
  BluePine,

  /// <summary>A small one.</summary>
  YoungPine,

  /// <summary>A bush.</summary>
  Bush,

  /// <summary>A low and wide bush with yellow leaves.</summary>
  WideBush,

  /// <summary>A bush with red berries.</summary>
  Berries,

  /// <summary>White and yellow flowers.</summary>
  Daisies,

  /// <summary>Red, white, and violet flowers.</summary>
  Poppies,

  /// <summary>Violet flowers.</summary>
  Lavender,

  /// <summary>Wide leaves close to the ground.</summary>
  Fern,

  /// <summary>Some leaves of tall grass.</summary>
  Grass,

  /// <summary>Leaves as high as a child, with brown tops.</summary>
  Reeds
}
