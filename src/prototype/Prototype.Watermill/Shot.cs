// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Prototype.Watermill;

/// <summary>A camera that a command line describes completely, with or without a perspective.</summary>
internal sealed record Shot {
  /// <summary>Farthest plane, in meters after the target. A close one gives the shadows more detail.</summary>
  private const float DEPTH = 48;

  /// <summary>Whether what is far looks smaller.</summary>
  public bool HasPerspective { get; init; } = true;

  /// <summary>Point at the center of the screen, which is also what is in focus.</summary>
  public Vector3 Target { get; init; } = new(0.6f, 1.9f, 0);

  /// <summary>Degrees around the target. Without any, the camera is at +Z.</summary>
  public float Yaw { get; init; }

  /// <summary>Degrees between the ground and the direction to the camera.</summary>
  public float Elevation { get; init; } = 19;

  /// <summary>Degrees between the bottom and the top of the screen.</summary>
  public float FieldOfView { get; init; } = 22;

  /// <summary>Meters from the bottom to the top of the screen, at the target.</summary>
  public float Height { get; init; } = 14;

  /// <summary>Meters from the camera to the target. Without a perspective, it only has to be out of the scene.</summary>
  public float Distance => HasPerspective ? Height / (2 * MathF.Tan(Radians(FieldOfView) / 2)) : 40;

  /// <summary>Unit vector from the target to the camera.</summary>
  public Vector3 Direction {
    get
    {
      var (sine, cosine) = MathF.SinCos(Radians(Elevation));
      var (side, front) = MathF.SinCos(Radians(Yaw));
      return new Vector3(cosine * side, sine, cosine * front);
    }
  }

  public Matrix4x4 View => Matrix4x4.CreateLookAt(Target + Direction * Distance, Target, Vector3.UnitY);

  public Matrix4x4 GetProjection(float aspect)
    => HasPerspective
      ? Matrix4x4.CreatePerspectiveFieldOfView(Radians(FieldOfView), aspect, Distance * 0.2f, Distance + DEPTH)
      : Matrix4x4.CreateOrthographic(Height * aspect, Height, 1, Distance + DEPTH);

  private static float Radians(float degrees)
    => float.DegreesToRadians(degrees);
}
