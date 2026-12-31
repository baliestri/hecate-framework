// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Roxy.Entities;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Scene;

/// <summary>Everything that moves in the showcase. It needs no window, so tests run it as it is.</summary>
public sealed class SceneStage {
  private const float HALF_BOARD = 6; // From the center to each edge.
  private const string RING = "_Ring"; // How the names of the shapes that turn end.
  private const float RING_SPEED = 1.2f;

  private readonly BlockSystem.Runner _blockSystem;
  private readonly BlockField _field;
  private readonly MeshId _markerMesh;
  private readonly SpinSystem.Runner _spinSystem;
  private readonly World _world;
  private Entity? _marker;

  /// <summary>Fills a world, which must have <see cref="EngineModule" /> and <see cref="SceneModule" />.</summary>
  public SceneStage(World world, ShapeModel model) {
    ArgumentNullException.ThrowIfNull(world);
    ArgumentNullException.ThrowIfNull(model);
    _world = world;
    foreach (var (name, entity) in model.Place(world))
      if (name.EndsWith(RING, StringComparison.Ordinal)) {
        world.Add(entity, new Spin { Rest = GetTransform(entity).World, Speed = RING_SPEED });
      }

    _field = new BlockField(world, model.GetMesh(ShapeModel.BLOCK));
    _markerMesh = model.GetMesh(ShapeModel.MARKER);
    _blockSystem = BlockSystem.Prepare(world);
    _spinSystem = SpinSystem.Prepare(world);
  }

  /// <summary>Block under the pointer, or null.</summary>
  public int? Hovered { get; private set; }

  /// <summary>Returns where a point of the screen meets the board, or null when it is outside or cannot be seen.</summary>
  public static Vector3? FindGround(ICamera camera, Vector2 pointer, float aspect) {
    ArgumentNullException.ThrowIfNull(camera);
    return camera.GetRay(pointer, aspect).HitPlane(0) is { } ground && MathF.Abs(ground.X) <= HALF_BOARD &&
           MathF.Abs(ground.Z) <= HALF_BOARD && camera.Planes.Contains(camera.GetDepth(ground))
      ? ground
      : null;
  }

  /// <summary>Advances the scene.</summary>
  /// <param name="camera">Camera that shows it.</param>
  /// <param name="pointer">Point of the screen from (0, 0) to (1, 1), or null without a pointer.</param>
  /// <param name="aspect">Width of the screen divided by its height.</param>
  /// <param name="seconds">Time since the previous call.</param>
  public void Update(ICamera camera, Vector2? pointer, float aspect, float seconds) {
    var touch = new Touch(pointer is { } point ? FindGround(camera, point, aspect) : null, seconds);
    _blockSystem.Run(default, touch);
    _spinSystem.Run(default, touch);
    Hovered = pointer is { } target ? _field.Find(camera, target, aspect) : null;
    ShowMarker();
  }

  /// <summary>Paints the block under the pointer, if there is one.</summary>
  public void Click() {
    if (Hovered is { } index) { _field.Toggle(index); }
  }

  /// <summary>The marker is an entity only while there is something to mark.</summary>
  private void ShowMarker() {
    if (Hovered is not { } index) {
      if (_marker is { } old) { _world.Destroy(old); }

      _marker = null;
      return;
    }

    var transform = new Transform { World = Matrix4x4.CreateTranslation(_field.GetTop(index)) };
    if (_marker is { } marker) {
      using var write = _world.Write();
      write.Set(marker, transform);
      return;
    }

    var entity = _world.Create();
    _world.Add(entity, transform);
    _world.Add(entity, new MeshRenderer { Mesh = _markerMesh, Tint = Vector4.One });
    _marker = entity;
  }

  private Transform GetTransform(Entity entity) {
    using var read = _world.Read();
    return read.Get<Transform>(entity);
  }
}
