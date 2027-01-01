// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Graphics;

namespace Prototype.Liquids;

/// <summary>Meshes of the showcase.</summary>
/// <param name="Ground">The one of <see cref="Shapes.CreateGround()" />.</param>
/// <param name="Square">The one of <see cref="Shapes.CreateSurface" />, with a side of one meter.</param>
/// <param name="Box">The one of <see cref="Shapes.CreateBox" />.</param>
/// <param name="Pond">A surface with a side of <see cref="LiquidStage.POND_SIDE" />.</param>
/// <param name="Tank">A surface with a side of <see cref="LiquidStage.TANK_SIDE" />.</param>
/// <param name="Crust">The same, with the image of <see cref="Shapes.CreateCrust" />.</param>
/// <param name="Lamp">A box with light of its own.</param>
/// <param name="Valley">The one of <see cref="RiverShapes.CreateGround" />.</param>
/// <param name="Slope">The slope of <see cref="RiverShapes.CreateWater" />.</param>
/// <param name="Fall">The fall of the same river.</param>
/// <param name="Pool">The pool of the same river.</param>
public sealed record StageMeshes(
  MeshId Ground,
  MeshId Square,
  MeshId Box,
  MeshId Pond,
  MeshId Tank,
  MeshId Crust,
  MeshId Lamp,
  MeshId Valley,
  MeshId Slope,
  MeshId Fall,
  MeshId Pool);
