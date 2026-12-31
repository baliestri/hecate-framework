// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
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

  /// <summary>Distance from the ground to the top of a block that has not risen, in meters.</summary>
  public const float TOP = 0.2f;

  private const float GRAB_DISTANCE = 0.7f;

  private readonly Entity[] _blocks = new Entity[SIDE * SIDE];
  private readonly bool[] _painted = new bool[SIDE * SIDE];
  private readonly World _world;

  /// <summary>Creates one entity per block, one meter apart, around the origin.</summary>
  public BlockField(World world, MeshId mesh) {
    ArgumentNullException.ThrowIfNull(world);
    _world = world;
    for (var index = 0; index < _blocks.Length; index++) {
      var place = GetPlace(index);
      var entity = _blocks[index] = world.Create();
      world.Add(entity, new Transform { World = Matrix4x4.CreateTranslation(place) });
      world.Add(entity, new MeshRenderer { Mesh = mesh, Tint = GetTint(index) });
      world.Add(entity, new Block { Place = place });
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

  /// <summary>Returns the center of the top of a block, wherever it is now.</summary>
  public Vector3 GetTop(int index) {
    using var read = _world.Read();
    return GetTop(read.Get<Transform>(_blocks[index]));
  }

  /// <summary>Returns the block whose top is closest to a point of the screen, or null when none is near.</summary>
  /// <remarks>
  ///   The ground under the pointer is not enough here, because a block that has risen covers others. Close enough is the
  ///   same part of the screen everywhere, so with a perspective it is more meters for what is farther than the target.
  /// </remarks>
  /// <param name="camera">Camera that shows the blocks.</param>
  /// <param name="pointer">Point from (0, 0) at the top left to (1, 1) at the bottom right.</param>
  /// <param name="aspect">Width of the screen divided by its height.</param>
  public int? Find(ICamera camera, Vector2 pointer, float aspect) {
    ArgumentNullException.ThrowIfNull(camera);
    // From parts of the screen to meters at the target, so that the zoom does not change how close is close enough.
    var scale = new Vector2(camera.Height * aspect, camera.Height);
    int? found = null;
    var closest = GRAB_DISTANCE;
    using var read = _world.Read();
    for (var index = 0; index < _blocks.Length; index++) {
      var top = GetTop(read.Get<Transform>(_blocks[index]));
      if (!camera.Planes.Contains(camera.GetDepth(top)) ||
          camera.Project(top, aspect) is not { } place) { continue; }

      var distance = Vector2.Distance(place * scale, pointer * scale);
      if (distance >= closest) { continue; }

      closest = distance;
      found = index;
    }

    return found;
  }

  /// <summary>Paints a block, or gives its color back.</summary>
  public void Toggle(int index) {
    _painted[index] = !_painted[index];
    using var write = _world.Write();
    write.Get<MeshRenderer>(_blocks[index]).Tint = GetTint(index);
  }

  private static Vector3 GetTop(in Transform transform)
    => transform.World.Translation + new Vector3(0, TOP, 0);

  private Vector4 GetTint(int index)
    => LinearColor.FromRgb(_painted[index] ? 0xFFB03Bu : index % 2 == 0 ? 0x3F7FBFu : 0x5B93C9u);
}
