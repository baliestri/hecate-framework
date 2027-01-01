// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;

namespace Sylphie.Engine;

/// <summary>Orthographic camera that orbits a target in animated quarter turns.</summary>
public sealed class OrbitCamera : ICamera {
  /// <summary>How long a quarter turn takes.</summary>
  public const float TURN_SECONDS = 0.3f;

  /// <summary>Smallest <see cref="Height" />, with the camera zoomed in.</summary>
  public const float MINIMUM_HEIGHT = 7;

  /// <summary>Largest <see cref="Height" />, with the camera zoomed out.</summary>
  public const float MAXIMUM_HEIGHT = 16;

  /// <summary>Meters to the target, unless the elevation is low.</summary>
  private const float LEAST_DISTANCE = 40;

  /// <summary>
  ///   Meters of the screen, under the target, that can show ground without any of it being behind the camera. It is more
  ///   than half of <see cref="MAXIMUM_HEIGHT" />, for a ground that is under the target.
  /// </summary>
  private const float GROUND = 10;

  private readonly CameraMotion _motion = new();

  /// <summary>
  ///   Angle around the target before any turn, in radians, which is 45° unless the game says so. With 0 the camera is
  ///   at +Z, and with 90° it is at +X. The turns are quarters from there.
  /// </summary>
  /// <exception cref="ArgumentOutOfRangeException">It is more than a whole turn to either side.</exception>
  public float StartingYaw {
    get => _motion.StartingYaw;
    init => _motion.StartingYaw = CameraMotion.Verify(value, -MathF.Tau, MathF.Tau);
  }

  /// <summary><see cref="Height" /> before any zoom, which is 13 unless the game says so.</summary>
  /// <exception cref="ArgumentOutOfRangeException">It is out of the limits of the zoom.</exception>
  public float StartingHeight {
    get => _motion.StartingHeight;
    init => _motion.StartingHeight = CameraMotion.Verify(value, MINIMUM_HEIGHT, MAXIMUM_HEIGHT);
  }

  /// <summary>
  ///   Angle between the ground and the direction to the camera, in radians, which is 30° unless the game says so. It has
  ///   the limits of the one of a <see cref="PerspectiveCamera" />.
  /// </summary>
  /// <exception cref="ArgumentOutOfRangeException">It is out of the limits.</exception>
  public float Elevation {
    get;
    init
      => field = CameraMotion.Verify(value, PerspectiveCamera.MINIMUM_ELEVATION,
        PerspectiveCamera.MAXIMUM_ELEVATION);
  } = MathF.PI / 6;

  /// <summary>Point at the center of the screen.</summary>
  public Vector3 Target { get; set; }

  /// <summary>
  ///   Meters from the camera to the target, such as to choose where the fog of a frame starts. They are 40, and more when
  ///   the <see cref="Elevation" /> is so low that the camera would be in the ground at the bottom of the screen.
  /// </summary>
  public float Distance => MathF.Max(LEAST_DISTANCE, GROUND / MathF.Tan(Elevation));

  /// <summary>World units visible from the bottom to the top of the screen.</summary>
  public float Height => _motion.Height;

  /// <summary>Angle of the camera around the target, in radians, including the turn in progress.</summary>
  public float Yaw => _motion.Yaw;

  /// <summary>Unit vector from the target to the camera.</summary>
  public Vector3 Direction => _motion.GetDirection(Elevation);

  /// <summary>Unit vector that points to the right of the screen, along the ground.</summary>
  public Vector3 Right => _motion.Right;

  /// <summary>Distances between which the projection shows things, which the zoom does not change.</summary>
  public ClipPlanes Planes => new(0.1f, Distance * 2);

  /// <summary>Matrix that takes points from the world to the camera.</summary>
  public Matrix4x4 View => Matrix4x4.CreateLookAt(Target + Direction * Distance, Target, Vector3.UnitY);

  /// <summary>Queues quarter turns; each one plays in full, and opposite turns cancel out.</summary>
  public void Turn(int quarters)
    => _motion.Turn(quarters);

  /// <summary>Zooms in by the given number of world units, or out when it is negative.</summary>
  public void Zoom(float steps)
    => _motion.Zoom(steps);

  /// <summary>Returns the projection for a screen with the given width divided by height.</summary>
  public Matrix4x4 GetProjection(float aspect) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(aspect);
    var (near, far) = Planes;
    return Matrix4x4.CreateOrthographic(Height * aspect, Height, near, far);
  }

  /// <summary>Returns the ray under a point of the screen, from (0, 0) at the top left to (1, 1) at the bottom right.</summary>
  public Ray GetRay(Vector2 point, float aspect) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(aspect);
    var up = Vector3.Cross(Direction, Right);
    var offset = Right * ((point.X - 0.5f) * Height * aspect) + up * ((0.5f - point.Y) * Height);
    return new Ray(Target + Direction * Distance + offset, -Direction);
  }

  /// <inheritdoc />
  Vector2? ICamera.Project(Vector3 point, float aspect)
    => Project(point, aspect);

  /// <summary>
  ///   Returns how many meters a point is from the camera, in the direction that it looks, which is the distance of the
  ///   fog and of the depth of field. It is negative behind the camera.
  /// </summary>
  public float GetDepth(Vector3 point)
    => Distance - Vector3.Dot(point - Target, Direction);

  /// <summary>Advances the turn and the zoom.</summary>
  public void Update(float seconds)
    => _motion.Update(seconds);

  /// <summary>Returns where a point of the world appears, in the same units as <see cref="GetRay" />.</summary>
  public Vector2 Project(Vector3 point, float aspect) {
    var clip = Vector4.Transform(point, View * GetProjection(aspect));
    return new Vector2(clip.X * 0.5f + 0.5f, 0.5f - clip.Y * 0.5f);
  }
}
