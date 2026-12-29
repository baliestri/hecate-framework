// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;

namespace Sylphie.Engine;

/// <summary>Orthographic camera that orbits a target in animated quarter turns.</summary>
public sealed class OrbitCamera {
  /// <summary>How long a quarter turn takes.</summary>
  public const float TURN_SECONDS = 0.3f;

  /// <summary>Smallest <see cref="Height" />, with the camera zoomed in.</summary>
  public const float MINIMUM_HEIGHT = 7;

  /// <summary>Largest <see cref="Height" />, with the camera zoomed out.</summary>
  public const float MAXIMUM_HEIGHT = 16;

  private const float ELEVATION = MathF.PI / 6;

  private float _heightGoal = 13;
  private int _pending;
  private int _quarter;
  private float _remaining;
  private int _turn;

  /// <summary>Point at the center of the screen.</summary>
  public Vector3 Target { get; set; }

  /// <summary>Meters from the camera to the target, such as to choose where the fog of a frame starts.</summary>
  public float Distance { get; } = 40;

  /// <summary>World units visible from the bottom to the top of the screen.</summary>
  public float Height { get; private set; } = 13;

  /// <summary>Angle of the camera around the target, in radians, including the turn in progress.</summary>
  public float Yaw {
    get
    {
      var progress = Easing.SmoothStep(0, TURN_SECONDS, TURN_SECONDS - _remaining);
      return (_quarter - _turn * (1 - progress) + 0.5f) * (MathF.PI / 2);
    }
  }

  /// <summary>Unit vector from the target to the camera.</summary>
  public Vector3 Direction
    => new(MathF.Cos(ELEVATION) * MathF.Sin(Yaw), MathF.Sin(ELEVATION), MathF.Cos(ELEVATION) * MathF.Cos(Yaw));

  /// <summary>Unit vector that points to the right of the screen, along the ground.</summary>
  public Vector3 Right => new(MathF.Cos(Yaw), 0, -MathF.Sin(Yaw));

  /// <summary>Matrix that takes points from the world to the camera.</summary>
  public Matrix4x4 View => Matrix4x4.CreateLookAt(Target + Direction * Distance, Target, Vector3.UnitY);

  /// <summary>Queues quarter turns; each one plays in full, and opposite turns cancel out.</summary>
  public void Turn(int quarters)
    => _pending += quarters;

  /// <summary>Zooms in by the given number of world units, or out when it is negative.</summary>
  public void Zoom(float steps)
    => _heightGoal = Math.Clamp(_heightGoal - steps, MINIMUM_HEIGHT, MAXIMUM_HEIGHT);

  /// <summary>Returns the projection for a screen with the given width divided by height.</summary>
  public Matrix4x4 GetProjection(float aspect) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(aspect);
    return Matrix4x4.CreateOrthographic(Height * aspect, Height, 0.1f, Distance * 2);
  }

  /// <summary>Returns the ray under a point of the screen, from (0, 0) at the top left to (1, 1) at the bottom right.</summary>
  public Ray GetRay(Vector2 point, float aspect) {
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(aspect);
    var up = Vector3.Cross(Direction, Right);
    var offset = Right * ((point.X - 0.5f) * Height * aspect) + up * ((0.5f - point.Y) * Height);
    return new Ray(Target + Direction * Distance + offset, -Direction);
  }

  /// <summary>Returns where a point of the world appears, in the same units as <see cref="GetRay" />.</summary>
  public Vector2 Project(Vector3 point, float aspect) {
    var clip = Vector4.Transform(point, View * GetProjection(aspect));
    return new Vector2(clip.X * 0.5f + 0.5f, 0.5f - clip.Y * 0.5f);
  }

  /// <summary>Advances the turn and the zoom.</summary>
  public void Update(float seconds) {
    ArgumentOutOfRangeException.ThrowIfNegative(seconds);
    Height = Easing.Damp(Height, _heightGoal, 12, seconds);
    while (true) {
      var step = MathF.Min(seconds, _remaining);
      _remaining -= step;
      seconds -= step;
      if (_remaining > 0 ||
          _pending == 0) { return; }

      _turn = Math.Sign(_pending);
      _pending -= _turn;
      _quarter = (_quarter + _turn) % 4;
      _remaining = TURN_SECONDS;
    }
  }
}
