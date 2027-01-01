// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.InteropServices;

namespace Sylphie.Graphics;

/// <summary>The part of the world that the shadow map of a frame covers, as a square seen from the sun.</summary>
/// <param name="ViewProjection">Matrix that takes points from the world to the map.</param>
/// <param name="Texel">Side of a texel, in world units.</param>
/// <param name="Depth">World units between the nearest and the farthest depth of the map.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct ShadowArea(Matrix4x4 ViewProjection, float Texel, float Depth) {
  /// <summary>Texels around the area, for its move to a whole texel and for the softness of the edges.</summary>
  private const int BORDER = 3;

  /// <summary>The radius is a multiple of this, so that rounding errors do not change the size of the texels.</summary>
  private const float RADIUS_STEP = 0.25f;

  /// <summary>Space before the nearest caster and after the farthest receiver.</summary>
  private const float DEPTH_MARGIN = 0.1f;

  /// <summary>Surrounds what the camera sees between the lowest and the highest point of the scene.</summary>
  /// <param name="view">Matrix that takes points from the world to the camera.</param>
  /// <param name="projection">Matrix that takes points from the camera to the screen.</param>
  /// <param name="sun">Unit vector from the scene to the sun.</param>
  /// <param name="scene">Box around everything that receives a shadow, whether or not it casts one.</param>
  /// <param name="casters">Box around what only casts them, which changes nothing but how close to the sun they start.</param>
  /// <param name="size">Texels on each side of the map.</param>
  /// <exception cref="ArgumentException">A matrix cannot be inverted.</exception>
  internal static ShadowArea Create(in Matrix4x4 view, in Matrix4x4 projection, Vector3 sun, in Bounds scene,
    in Bounds casters, uint size) {
    if (!Matrix4x4.Invert(view, out var toWorld)) {
      throw new ArgumentException("The view cannot be inverted.", nameof(view));
    }

    if (!Matrix4x4.Invert(projection, out var toView)) {
      throw new ArgumentException("The projection cannot be inverted.", nameof(projection));
    }

    // A sphere has the same size from every side, so neither the turns of the camera nor the sun change the texels.
    var (center, radius) = FindVisible(toWorld, toView, scene);
    radius = MathF.Max(MathF.Ceiling(radius / RADIUS_STEP), 1) * RADIUS_STEP;
    var texel = 2 * radius / (size - 2 * BORDER);
    var up = MathF.Abs(sun.Y) > 0.999f ? Vector3.UnitZ : Vector3.UnitY;
    var toSun = Matrix4x4.CreateLookAt(Vector3.Zero, -sun, up);
    center = Vector3.Transform(center, toSun);
    var x = MathF.Round(center.X / texel) * texel;
    var y = MathF.Round(center.Y / texel) * texel;

    // What casts a shadow on the area is always inside the square, but can be anywhere between it and the sun.
    var bottom = center.Z - radius - DEPTH_MARGIN;
    var top = scene.IsEmpty ? center.Z + radius : MathF.Max(scene.Transform(toSun).Maximum.Z, center.Z - radius);
    if (!casters.IsEmpty) { top = MathF.Max(casters.Transform(toSun).Maximum.Z, top); }

    top += DEPTH_MARGIN;
    var half = texel * size / 2;
    var toMap = Matrix4x4.CreateOrthographicOffCenter(x - half, x + half, y - half, y + half, -top, -bottom);
    return new ShadowArea(toSun * toMap, texel, top - bottom);
  }

  /// <summary>Returns a sphere around the part of the view between the lowest and the highest point of the scene.</summary>
  /// <remarks>It is found in the space of the camera, where it does not change when the camera moves or turns.</remarks>
  private static (Vector3 Center, float Radius) FindVisible(in Matrix4x4 toWorld, in Matrix4x4 toView,
    in Bounds scene) {
    Span<Vector3> corners = stackalloc Vector3[8];
    Span<float> heights = stackalloc float[8];
    for (var index = 0; index < 8; index++) {
      var clip = new Vector4((index & 1) == 0 ? -1 : 1, (index & 2) == 0 ? -1 : 1, (index & 4) == 0 ? 0 : 1, 1);
      var corner = Vector4.Transform(clip, toView);
      corners[index] = new Vector3(corner.X, corner.Y, corner.Z) / corner.W;
      heights[index] = Vector3.Transform(corners[index], toWorld).Y;
    }

    // The corners of the part are the ones of the view inside the heights, and where its edges cross them.
    Span<Vector3> points = stackalloc Vector3[8 + 12 * 2];
    var count = 0;
    for (var index = 0; index < 8; index++) {
      if (heights[index] >= scene.Minimum.Y &&
          heights[index] <= scene.Maximum.Y) { points[count++] = corners[index]; }

      for (var axis = 1; axis < 8; axis <<= 1) {
        if ((index & axis) != 0) { continue; }

        var other = index | axis;
        foreach (var height in (ReadOnlySpan<float>)[scene.Minimum.Y, scene.Maximum.Y]) {
          if (heights[index] < height == heights[other] < height) { continue; }

          var progress = (height - heights[index]) / (heights[other] - heights[index]);
          points[count++] = Vector3.Lerp(corners[index], corners[other], progress);
        }
      }
    }

    var box = Bounds.Empty;
    foreach (var point in points[..count]) box = box.Union(new Bounds(point, point));

    if (box.IsEmpty) { return (toWorld.Translation, 0); }

    var center = (box.Minimum + box.Maximum) / 2;
    var radius = 0f;
    foreach (var point in points[..count]) radius = MathF.Max(radius, Vector3.Distance(center, point));

    return (Vector3.Transform(center, toWorld), radius);
  }
}
