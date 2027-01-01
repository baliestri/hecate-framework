// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;

namespace Sylphie.Engine;

/// <summary>
///   Camera with a narrow perspective that orbits a target in animated quarter turns. What is at the target has the same
///   size as with an <see cref="OrbitCamera" />, and what is farther is smaller. The time of a turn and the limits of the
///   zoom are the same too.
/// </summary>
public sealed class PerspectiveCamera : ICamera {
  /// <summary>Smallest <see cref="FieldOfView" />, which is 10°.</summary>
  public const float MINIMUM_FIELD_OF_VIEW = MathF.PI / 18;

  /// <summary>Largest <see cref="FieldOfView" />, which is 60°.</summary>
  public const float MAXIMUM_FIELD_OF_VIEW = MathF.PI / 3;

  /// <summary>Smallest <see cref="Elevation" />, which is 10°.</summary>
  public const float MINIMUM_ELEVATION = MathF.PI / 18;

  /// <summary>Largest <see cref="Elevation" />, which is 80°.</summary>
  public const float MAXIMUM_ELEVATION = MathF.PI * 4 / 9;

  /// <summary>Closest plane, for each meter to the target.</summary>
  private const float NEAR = 0.1f;

  /// <summary>How far below the target the ground can be and still be seen whole, for each meter to the target.</summary>
  private const float GROUND = 0.2f;

  /// <summary>Limit of the farthest plane, for each meter to the target, when the top of the screen is almost level.</summary>
  private const float FARTHEST = 4;

  /// <summary>Closer than this, in meters, or behind the camera, a point has no place on the screen.</summary>
  private const float LEAST_DEPTH = 0.0001f;

  private readonly CameraMotion _motion = new();

  /// <summary>Angle between the bottom and the top of the screen, in radians. It starts at 20°.</summary>
  /// <exception cref="ArgumentOutOfRangeException">It is out of the limits.</exception>
  public float FieldOfView {
    get;
    init => field = CameraMotion.Verify(value, MINIMUM_FIELD_OF_VIEW, MAXIMUM_FIELD_OF_VIEW);
  } = MathF.PI / 9;

  /// <summary>Angle between the ground and the direction to the camera, in radians. It starts at 30°.</summary>
  /// <exception cref="ArgumentOutOfRangeException">It is out of the limits.</exception>
  public float Elevation {
    get;
    init => field = CameraMotion.Verify(value, MINIMUM_ELEVATION, MAXIMUM_ELEVATION);
  } = MathF.PI / 6;

  /// <summary>
  ///   Planes in place of the ones that the camera finds, or null. They do not follow the zoom, so who chooses them
  ///   changes them.
  /// </summary>
  /// <exception cref="ArgumentOutOfRangeException">
  ///   The closest one is not above zero, the farthest one is not above it, or one of them is not finite.
  /// </exception>
  public ClipPlanes? CustomPlanes {
    get;
    set
    {
      if (value is { } planes &&
          !(planes.Near > 0 && planes.Far > planes.Near && float.IsFinite(planes.Far))) {
        throw new ArgumentOutOfRangeException(nameof(value), value, "The planes must be finite, with 0 < Near < Far.");
      }

      field = value;
    }
  }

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
    init => _motion.StartingHeight = CameraMotion.Verify(value, OrbitCamera.MINIMUM_HEIGHT, OrbitCamera.MAXIMUM_HEIGHT);
  }

  /// <summary>Point at the center of the screen.</summary>
  public Vector3 Target { get; set; }

  /// <summary>
  ///   Meters from the camera to the target, which change with the zoom, such as to choose what is in focus in a frame.
  /// </summary>
  public float Distance => Height / (2 * MathF.Tan(FieldOfView / 2));

  /// <summary>Meters visible from the bottom to the top of the screen, at the target.</summary>
  public float Height => _motion.Height;

  /// <summary>Angle of the camera around the target, in radians, including the turn in progress.</summary>
  public float Yaw => _motion.Yaw;

  /// <summary>Unit vector from the target to the camera.</summary>
  public Vector3 Direction => _motion.GetDirection(Elevation);

  /// <summary>Unit vector that points to the right of the screen, along the ground.</summary>
  public Vector3 Right => _motion.Right;

  /// <summary>
  ///   Distances between which the projection shows things now: the <see cref="CustomPlanes" />, or the ones that suit
  ///   the zoom, the field of view, and the elevation.
  /// </summary>
  public ClipPlanes Planes => CustomPlanes ?? new ClipPlanes(Distance * NEAR, FindFarthest());

  /// <summary>Matrix that takes points from the world to the camera.</summary>
  public Matrix4x4 View => Matrix4x4.CreateLookAt(Target + Direction * Distance, Target, Vector3.UnitY);

  /// <summary>Queues quarter turns; each one plays in full, and opposite turns cancel out.</summary>
  public void Turn(int quarters)
    => _motion.Turn(quarters);

  /// <summary>Zooms in by the given number of meters at the target, or out when it is negative.</summary>
  public void Zoom(float steps)
    => _motion.Zoom(steps);

  /// <summary>Returns the projection for a screen with the given width divided by height.</summary>
  public Matrix4x4 GetProjection(float aspect) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(aspect);
    var (near, far) = Planes;
    return Matrix4x4.CreatePerspectiveFieldOfView(FieldOfView, aspect, near, far);
  }

  /// <summary>
  ///   Returns the ray from the camera to a point of the screen, from (0, 0) at the top left to (1, 1) at the bottom
  ///   right.
  /// </summary>
  public Ray GetRay(Vector2 point, float aspect) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(aspect);
    var up = Vector3.Cross(Direction, Right);
    var offset = Right * ((point.X - 0.5f) * Height * aspect) + up * ((0.5f - point.Y) * Height);
    var toTarget = Direction * -Distance;
    return new Ray(Target - toTarget, Vector3.Normalize(toTarget + offset));
  }

  /// <summary>
  ///   Returns where a point of the world appears, in the same units as <see cref="GetRay" />, or null when it is behind
  ///   the camera. Out of the screen, it is not from 0 to 1. The <see cref="Planes" /> change nothing.
  /// </summary>
  public Vector2? Project(Vector3 point, float aspect) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(aspect);
    var depth = GetDepth(point);
    if (!(depth > LEAST_DEPTH)) { return null; }

    var offset = point - Target;
    var height = Height * depth / Distance;
    return new Vector2(0.5f + Vector3.Dot(offset, Right) / (height * aspect),
      0.5f - Vector3.Dot(offset, Vector3.Cross(Direction, Right)) / height);
  }

  /// <summary>
  ///   Returns how many meters a point is from the camera, in the direction that it looks, which is the distance of the
  ///   fog and of the depth of field. It is negative behind the camera.
  /// </summary>
  public float GetDepth(Vector3 point)
    => Distance - Vector3.Dot(point - Target, Direction);

  /// <summary>Advances the turn and the zoom.</summary>
  public void Update(float seconds)
    => _motion.Update(seconds);

  /// <summary>
  ///   Returns the distance where the top of the screen meets the lowest ground. Above that ground, nothing on the screen
  ///   is farther. When the top of the screen is level or looks at the sky, it never meets it.
  /// </summary>
  private float FindFarthest() {
    var half = FieldOfView / 2;
    var descent = MathF.Sin(Elevation - half);
    var ground = (MathF.Sin(Elevation) + GROUND) * MathF.Cos(half);
    return Distance * (ground < FARTHEST * descent ? ground / descent : FARTHEST);
  }
}
