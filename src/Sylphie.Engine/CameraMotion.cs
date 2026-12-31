// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;

namespace Sylphie.Engine;

/// <summary>The quarter turns and the zoom of a camera around its target, which are the same with any projection.</summary>
internal sealed class CameraMotion {
  private float _heightGoal = 13;
  private int _pending;
  private int _quarter;
  private float _remaining;
  private int _turn;

  /// <summary>Meters visible from the bottom to the top of the screen, at the target.</summary>
  internal float Height { get; private set; } = 13;

  /// <summary>Angle around the target, in radians, including the turn in progress.</summary>
  internal float Yaw {
    get
    {
      var progress = Easing.SmoothStep(0, OrbitCamera.TURN_SECONDS, OrbitCamera.TURN_SECONDS - _remaining);
      return (_quarter - _turn * (1 - progress) + 0.5f) * (MathF.PI / 2);
    }
  }

  /// <summary>Unit vector that points to the right of the screen, along the ground.</summary>
  internal Vector3 Right => new(MathF.Cos(Yaw), 0, -MathF.Sin(Yaw));

  /// <summary>Returns the unit vector from the target to a camera with an elevation, in radians.</summary>
  internal Vector3 GetDirection(float elevation)
    => new(MathF.Cos(elevation) * MathF.Sin(Yaw), MathF.Sin(elevation), MathF.Cos(elevation) * MathF.Cos(Yaw));

  internal void Turn(int quarters)
    => _pending += quarters;

  internal void Zoom(float steps)
    => _heightGoal = Math.Clamp(_heightGoal - steps, OrbitCamera.MINIMUM_HEIGHT, OrbitCamera.MAXIMUM_HEIGHT);

  internal void Update(float seconds) {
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
      _remaining = OrbitCamera.TURN_SECONDS;
    }
  }
}
