// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.Engine;

namespace Prototype.Hd2d;

/// <summary>Makes the buildings that hide a character vanish, and appear again.</summary>
public sealed class Occlusion {
  /// <summary>Opacity of a building that hides the character.</summary>
  public const float LEAST_OPACITY = 0.25f;

  /// <summary>Points of the character that a building can hide: the chest and the head, at both sides.</summary>
  private const int POINTS = 4;

  private const float CHEST = 1.1f;
  private const float HEAD = 1.7f;
  private const float SIDE = 0.3f;

  /// <summary>How much farther from the character a building must be to appear again, in meters.</summary>
  private const float MARGIN = 0.2f;

  private const float RATE = 9;

  /// <summary>
  ///   Closer than this to where it goes, the opacity arrives, because it would only come closer forever.
  /// </summary>
  private const float ARRIVAL = 0.01f;

  private readonly IReadOnlyList<Building> _buildings;
  private readonly bool[] _isHiding;
  private readonly float[] _opacities;

  /// <summary>Starts with every building opaque.</summary>
  public Occlusion(IReadOnlyList<Building> buildings) {
    ArgumentNullException.ThrowIfNull(buildings);
    (_buildings, _isHiding, _opacities) = (buildings, new bool[buildings.Count], new float[buildings.Count]);
    Array.Fill(_opacities, 1);
  }

  /// <summary>Returns the opacity of a building, by its index.</summary>
  public float GetOpacity(int index)
    => _opacities[index];

  /// <summary>Whether a building hides the character, by its index.</summary>
  public bool IsHiding(int index)
    => _isHiding[index];

  /// <summary>Finds what hides the character now, and changes the opacities.</summary>
  /// <param name="camera">Camera that sees the village.</param>
  /// <param name="aspect">Width of the screen divided by its height.</param>
  /// <param name="feet">Where the character is.</param>
  /// <param name="seconds">Time since the previous frame.</param>
  public void Update(ICamera camera, float aspect, Vector3 feet, float seconds) {
    ArgumentNullException.ThrowIfNull(camera);
    Span<(Ray Ray, float Distance)> near = stackalloc (Ray, float)[POINTS];
    Span<(Ray Ray, float Distance)> far = stackalloc (Ray, float)[POINTS];
    near = near[..Aim(camera, aspect, feet, 0, near)];
    far = far[..Aim(camera, aspect, feet, MARGIN, far)];
    for (var index = 0; index < _buildings.Count; index++) {
      _isHiding[index] = Hides(_buildings[index], _isHiding[index] ? far : near);
      var goal = _isHiding[index] ? LEAST_OPACITY : 1;
      var opacity = Easing.Damp(_opacities[index], goal, RATE, seconds);
      _opacities[index] = MathF.Abs(opacity - goal) < ARRIVAL ? goal : opacity;
    }
  }

  /// <summary>
  ///   Writes the rays that go from the screen to the points of the character, and returns how many there are.
  /// </summary>
  private static int Aim(ICamera camera, float aspect, Vector3 feet, float margin, Span<(Ray, float)> rays) {
    var count = 0;
    for (var point = 0; point < POINTS; point++) {
      var height = point < 2 ? CHEST - margin : HEAD + margin;
      var side = (SIDE + margin) * (point % 2 == 0 ? 1 : -1);
      var place = feet + new Vector3(0, height, 0) + camera.Right * side;
      if (camera.Project(place, aspect) is not { } seen) { continue; }

      var ray = camera.GetRay(seen, aspect);
      rays[count++] = (ray, Vector3.Dot(place - ray.Origin, ray.Direction));
    }

    return count;
  }

  private static bool Hides(Building building, ReadOnlySpan<(Ray Ray, float Distance)> rays) {
    foreach (var volume in building.Volumes)
      foreach (var (ray, distance) in rays)
        if (volume.Blocks(ray, distance)) { return true; }

    return false;
  }
}
