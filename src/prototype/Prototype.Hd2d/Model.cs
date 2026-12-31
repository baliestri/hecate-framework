// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Hd2d;

/// <summary>The models of the village, whose names are the ones of the meshes in the file.</summary>
public enum Model {
  /// <summary>The ground, far beyond what the camera sees.</summary>
  Grass,

  /// <summary>The streets, and every other place without grass.</summary>
  Street,

  /// <summary>A house with red tiles, whose door looks to Z.</summary>
  Cottage,

  /// <summary>A house of slate with an awning, whose door looks to Z.</summary>
  Workshop,

  /// <summary>A house of old wood with leaves on the walls, whose door looks to X.</summary>
  Herbalist,

  /// <summary>A wall of stone, higher than a person.</summary>
  Wall,

  /// <summary>An arch over a street.</summary>
  Arch,

  /// <summary>A lamp, without what shines.</summary>
  Lamp,

  /// <summary>What shines in a lamp.</summary>
  LampLight,

  /// <summary>Wood inside of a circle of stones.</summary>
  Fire,

  /// <summary>Two round steps, and a table of stone.</summary>
  Altar,

  /// <summary>What shines over the altar.</summary>
  Crystal,

  /// <summary>Two meters of fence.</summary>
  Fence,

  /// <summary>Two meters of a fence that lost some boards.</summary>
  OldFence,

  /// <summary>The closed gate at the end of a street.</summary>
  Gate,

  /// <summary>A barrel.</summary>
  Barrel,

  /// <summary>A box of wood.</summary>
  Crate
}
