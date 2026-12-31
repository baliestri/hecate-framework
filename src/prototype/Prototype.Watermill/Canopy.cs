// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Watermill;

/// <summary>
///   The tops of the trees that are out of the screen, which only have to cast shadows. Their holes make the pools of
///   light and the rays in the air.
/// </summary>
internal static class Canopy {
  /// <summary>Cells of the image of the leaves, across and down.</summary>
  private const int COLUMNS = 4;

  private const int ROWS = 2;

  /// <summary>How much larger the screen is while looking for what it shows, because the blur goes beyond the edges.</summary>
  private const float MARGIN = 1.05f;

  /// <summary>
  ///   Places that the sun reaches, as a point, the two radii around it on the ground, and an angle.
  /// </summary>
  private readonly static (Vector3 Center, Vector2 Radius, float Angle)[] _clearings = [
    (new Vector3(0.2f, 0, 1.6f), new Vector2(6, 2.9f), -0.08f), // Who is on the path.
    (new Vector3(-4.2f, 2.6f, -4.4f), new Vector2(3.9f, 3.4f), 0.4f), // The door, and the left part of the front.
    (new Vector3(-3.9f, 1.4f, -5), new Vector2(1.7f, 1.6f), 0), // The steps of the door.
    (new Vector3(2.6f, 2.4f, -4.3f), new Vector2(2.3f, 2.2f), 0), // The wheel.
    (new Vector3(-10.6f, 6.4f, -2.6f), new Vector2(4.8f, 5), 0), // The large tree.
    (new Vector3(-10.5f, 1, -1), new Vector2(4.4f, 3.2f), 0.2f),
    (new Vector3(-6.4f, 0, 7), new Vector2(5.6f, 1.9f), 0.05f), // The fence.
    (new Vector3(-14, 4, -15), new Vector2(5, 3.4f), 0.2f), (new Vector3(6.5f, 3, -14), new Vector2(2.2f, 1.6f), 0),
    (new Vector3(10.2f, 0.5f, 1.8f), new Vector2(1.9f, 1.4f), 0.3f),
    (new Vector3(12.8f, 5.5f, -7), new Vector2(2.4f, 2.6f), 0),
    (new Vector3(9.4f, 0.4f, -3.4f), new Vector2(1.5f, 1.2f), 0.4f),
    (new Vector3(1, 0.6f, 7), new Vector2(2.6f, 1.6f), 0)
  ];

  /// <summary>
  ///   Builds them for a shot. A frame has nothing that only casts a shadow, so each part goes up along its ray of sun
  ///   until the shot does not see it.
  /// </summary>
  public static MeshData Build(Vector3 sun, Matrix4x4 viewProjection) {
    const float STEP = 0.85f;
    const float SIZE = 1.15f;
    const float HIGHEST = 80;
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, sun));
    var up = Vector3.Cross(sun, side);
    for (var row = 0; row < 82; row++)
      for (var column = 0; column < 62; column++) {
        var ground = new Vector2(-26 + column * STEP + Noise.Hash(column, row, 70) * STEP,
          -36 + row * STEP + Noise.Hash(column, row, 71) * STEP);
        if (IsClear(ground, sun)) { continue; }

        var foot = new Vector3(ground.X, 0, ground.Y);
        var (sine, cosine) = MathF.SinCos(Noise.Hash(column, row, 73) * MathF.Tau);
        var (right, top) = ((side * cosine + up * sine) * SIZE, (up * cosine - side * sine) * SIZE);
        var height = 13 + Noise.Hash(column, row, 72) * 4;
        while (height < HIGHEST &&
               IsSeen(foot + sun / sun.Y * height, right, top, viewProjection)) height += 1;

        Add(foot + sun / sun.Y * height, right, top, (column + row) % 3);
      }

    return new MeshData("Canopy", [.. vertices], [.. indices]) { AlphaCutoff = 0.5f };

    void Add(Vector3 center, Vector3 right, Vector3 top, int cell) {
      var first = (uint)vertices.Count;
      foreach (var corner in (ReadOnlySpan<Vector2>)
               [new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1)])
        vertices.Add(new MeshVertex(center + right * corner.X + top * corner.Y, sun, new Vector4(0.1f, 0.12f, 0.05f, 0)) {
          TextureCoordinate = new Vector2((cell + (corner.X + 1) / 2) / COLUMNS, (1 - corner.Y) / 2 / ROWS)
        });

      indices.AddRange([
        first, first + 1, first + 2, first, first + 2, first + 3, first, first + 2, first + 1, first, first + 3,
        first + 2
      ]);
    }
  }

  /// <summary>Returns whether the sun reaches a point through the trees.</summary>
  public static bool IsLit(Vector3 point, Vector3 sun)
    => IsClear(Project(point, sun), sun);

  /// <summary>Returns whether a corner of a card, or its center, is on the screen.</summary>
  private static bool IsSeen(Vector3 center, Vector3 right, Vector3 top, Matrix4x4 viewProjection) {
    foreach (var corner in (ReadOnlySpan<Vector2>)
             [Vector2.Zero, new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1)]) {
      var clip = Vector4.Transform(new Vector4(center + right * corner.X + top * corner.Y, 1), viewProjection);
      if (clip.W > 0 &&
          MathF.Abs(clip.X) < clip.W * MARGIN &&
          MathF.Abs(clip.Y) < clip.W * MARGIN) { return true; }
    }

    return false;
  }

  private static bool IsClear(Vector2 place, Vector3 sun) {
    var wobble = (Noise.Smooth(place.X * 0.8f, place.Y * 0.8f, 74) - 0.5f) * 0.9f;
    foreach (var (center, radius, angle) in _clearings) {
      var offset = Vector2.Transform(place - Project(center, sun), Matrix3x2.CreateRotation(-angle)) / radius;
      if (offset.Length() + wobble < 1) { return true; }
    }

    // A few holes anywhere, for spots of light in the shade.
    return place.Y < 9 && Noise.Smooth(place.X * 0.55f, place.Y * 0.55f, 75) > 0.88f;
  }

  /// <summary>Returns where the light that reaches a point would touch the ground.</summary>
  private static Vector2 Project(Vector3 point, Vector3 sun)
    => new(point.X - sun.X / sun.Y * point.Y, point.Z - sun.Z / sun.Y * point.Y);
}
