// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.Engine;

namespace Prototype.Hd2d;

/// <summary>
///   Both cameras of the showcase, of which one is seen. They receive the same commands, so going from one to the other
///   keeps the turn, the zoom, and what is at the target.
/// </summary>
public sealed class VillageCamera : ICamera {
  private readonly ICamera _orbit = new OrbitCamera();
  private readonly ICamera _perspective = new PerspectiveCamera();

  /// <summary>Whether what is far looks smaller.</summary>
  public bool HasPerspective { get; set; }

  private ICamera Shown => HasPerspective ? _perspective : _orbit;

  /// <inheritdoc />
  public Vector3 Target { get => _orbit.Target; set => (_orbit.Target, _perspective.Target) = (value, value); }

  /// <inheritdoc />
  public float Distance => Shown.Distance;

  /// <inheritdoc />
  public float Height => Shown.Height;

  /// <inheritdoc />
  public float Yaw => Shown.Yaw;

  /// <inheritdoc />
  public Vector3 Direction => Shown.Direction;

  /// <inheritdoc />
  public Vector3 Right => Shown.Right;

  /// <inheritdoc />
  public ClipPlanes Planes => Shown.Planes;

  /// <inheritdoc />
  public Matrix4x4 View => Shown.View;

  /// <inheritdoc />
  public void Turn(int quarters) {
    _orbit.Turn(quarters);
    _perspective.Turn(quarters);
  }

  /// <inheritdoc />
  public void Zoom(float steps) {
    _orbit.Zoom(steps);
    _perspective.Zoom(steps);
  }

  /// <inheritdoc />
  public void Update(float seconds) {
    _orbit.Update(seconds);
    _perspective.Update(seconds);
  }

  /// <inheritdoc />
  public Matrix4x4 GetProjection(float aspect)
    => Shown.GetProjection(aspect);

  /// <inheritdoc />
  public Ray GetRay(Vector2 point, float aspect)
    => Shown.GetRay(point, aspect);

  /// <inheritdoc />
  public Vector2? Project(Vector3 point, float aspect)
    => Shown.Project(point, aspect);

  /// <inheritdoc />
  public float GetDepth(Vector3 point)
    => Shown.GetDepth(point);
}
