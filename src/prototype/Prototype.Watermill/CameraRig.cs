// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;

namespace Prototype.Watermill;

/// <summary>Moves the shot to the sides and closer, with both cameras together, so that changing them moves nothing.</summary>
internal sealed class CameraRig(Options options) {
  /// <summary>Most meters to each side. Farther than this, the place ends.</summary>
  public const float REACH = 5;

  /// <summary>Meters in each second.</summary>
  private const float SPEED = 3;

  /// <summary>How fast the camera follows, so that it starts and stops softly.</summary>
  private const float SOFTNESS = 4;

  private readonly ICamera _orthographic = (options with { HasPerspective = false }).CreateCamera();
  private readonly ICamera _perspective = (options with { HasPerspective = true }).CreateCamera();
  private readonly Vector3 _start = options.Target;
  private float _goal;
  private float _offset;

  public ICamera Get(bool hasPerspective)
    => hasPerspective ? _perspective : _orthographic;

  /// <param name="side">-1 to the left, 1 to the right, or 0.</param>
  /// <param name="zoom">Meters closer, or farther when it is negative.</param>
  /// <param name="seconds">Time since the last time.</param>
  public void Move(float side, float zoom, float seconds) {
    _goal = Math.Clamp(_goal + side * SPEED * seconds, -REACH, REACH);
    _offset = float.Lerp(_goal, _offset, MathF.Exp(-SOFTNESS * seconds));
    foreach (var camera in (ReadOnlySpan<ICamera>)[_perspective, _orthographic]) {
      camera.Target = _start + camera.Right * _offset;
      camera.Zoom(zoom);
      camera.Update(seconds);
      Options.SetPlanes(camera);
    }
  }
}
