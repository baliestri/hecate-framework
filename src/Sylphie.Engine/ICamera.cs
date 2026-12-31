// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;

namespace Sylphie.Engine;

/// <summary>Camera that orbits a target in quarter turns, so that a game can change from one kind to another.</summary>
public interface ICamera {
  /// <summary>Point at the center of the screen.</summary>
  Vector3 Target { get; set; }

  /// <summary>Meters from the camera to the target.</summary>
  float Distance { get; }

  /// <summary>Meters visible from the bottom to the top of the screen, at the target.</summary>
  float Height { get; }

  /// <summary>Angle of the camera around the target, in radians, including the turn in progress.</summary>
  float Yaw { get; }

  /// <summary>Unit vector from the target to the camera.</summary>
  Vector3 Direction { get; }

  /// <summary>Unit vector that points to the right of the screen, along the ground.</summary>
  Vector3 Right { get; }

  /// <summary>Distances between which the projection shows things now.</summary>
  ClipPlanes Planes { get; }

  /// <summary>Matrix that takes points from the world to the camera.</summary>
  Matrix4x4 View { get; }

  /// <summary>Queues quarter turns; each one plays in full, and opposite turns cancel out.</summary>
  void Turn(int quarters);

  /// <summary>Zooms in by the given number of meters, or out when it is negative.</summary>
  void Zoom(float steps);

  /// <summary>Advances the turn and the zoom.</summary>
  void Update(float seconds);

  /// <summary>Returns the projection for a screen with the given width divided by height.</summary>
  Matrix4x4 GetProjection(float aspect);

  /// <summary>Returns the ray under a point of the screen, from (0, 0) at the top left to (1, 1) at the bottom right.</summary>
  Ray GetRay(Vector2 point, float aspect);

  /// <summary>
  ///   Returns where a point of the world appears, in the same units as <see cref="GetRay" />, or null when it is behind
  ///   the camera. Out of the screen, it is not from 0 to 1. The <see cref="Planes" /> change nothing.
  /// </summary>
  Vector2? Project(Vector3 point, float aspect);

  /// <summary>
  ///   Returns how many meters a point is from the camera, in the direction that it looks, which is the distance of the
  ///   fog and of the depth of field. It is negative behind the camera.
  /// </summary>
  float GetDepth(Vector3 point);
}
