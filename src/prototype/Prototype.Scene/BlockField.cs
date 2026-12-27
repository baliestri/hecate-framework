// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Roxy.Entities;
using Sylphie.Core;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Scene;

/// <summary>A square of blocks, all of them copies of one mesh.</summary>
public sealed class BlockField {
  /// <summary>Number of blocks on each side of the square.</summary>
  public const int SIDE = 9;

  private readonly Entity[] _blocks = new Entity[SIDE * SIDE];

  /// <summary>Creates one entity per block, one meter apart, around the origin.</summary>
  public BlockField(World world, MeshId mesh) {
    ArgumentNullException.ThrowIfNull(world);
    for (var index = 0; index < _blocks.Length; index++) {
      var entity = _blocks[index] = world.Create();
      world.Add(entity, new Transform { World = Matrix4x4.CreateTranslation(GetPlace(index)) });
      world.Add(entity, new MeshRenderer { Mesh = mesh, Tint = GetTint(index) });
    }
  }

  /// <summary>The entities, row by row.</summary>
  public IReadOnlyList<Entity> Blocks => _blocks;

  /// <summary>Returns the center of a block on the ground.</summary>
  public static Vector3 GetPlace(int index) {
    const int HALF = SIDE / 2;
    var (row, column) = Math.DivRem(index, SIDE);
    return new Vector3(column - HALF, 0, row - HALF);
  }

  private static Vector4 GetTint(int index)
    => LinearColor.FromRgb(index % 2 == 0 ? 0x3F7FBFu : 0x5B93C9u);
}
