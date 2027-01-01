// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;

namespace Prototype.Liquids;

/// <summary>Builds the river, which runs to where Z grows: a slope with a curve, a fall, and a pool with another curve.</summary>
public static class RiverShapes {
  /// <summary>Height of the water of the pool.</summary>
  public const float POOL_LEVEL = BOTTOM - DOWN;

  /// <summary>Where the water reaches the pool.</summary>
  public const float FOOT = -0.15f;

  /// <summary>Meters from the middle of the fall to each side of it.</summary>
  public const float FALL_SIDE = 1.65f;

  /// <summary>Height of the ground around the pool.</summary>
  private const float BOTTOM = -1.3f;

  /// <summary>Meters that the water is below the ground around it.</summary>
  private const float DOWN = 0.18f;

  private const float TOP = 1.2f; // Height of the ground at the edge of the rock.
  private const float EDGE = -1.25f;
  private const float ROCK = -1; // Where the rock ends. It is one square of the ground.
  private const float SLOPE = 0.16f;
  private const float END = Shapes.GROUND_SIDE / 2;

  /// <summary>How much the coordinates grow in each meter of the fall, which makes the water three times as fast.</summary>
  private const float FALL_RATE = 0.3f;

  /// <summary>Returns the height of the ground.</summary>
  public static float GetHeight(float x, float z) {
    var isHigh = z < ROCK;
    var bed = Math.Clamp((GetWidth(z) + 0.5f - MathF.Abs(x - GetMiddle(z))) / 0.8f, 0, 1);
    var ground = isHigh ? TOP + (EDGE - z) * SLOPE : BOTTOM;
    return ground - (isHigh ? 0.65f : 1.1f) * bed * bed * (3 - 2 * bed);
  }

  /// <summary>Returns the X of the middle of the river. It is straight around the fall.</summary>
  public static float GetMiddle(float z) {
    const float STRAIGHT = 3;
    var far = MathF.Max(MathF.Abs(z) - STRAIGHT, 0);
    return 1.5f * (1 - MathF.Cos(far * 0.45f)) * MathF.Sign(z);
  }

  /// <summary>Creates the ground, with the rock that the water falls from.</summary>
  public static MeshData CreateGround()
    => Shapes.CreateGround("River", GetHeight, GetColor);

  /// <summary>Creates the surface of the water.</summary>
  public static RiverParts CreateWater() {
    var slope = new List<Row>();
    for (var z = -END; z < EDGE - 0.1f; z += 0.25f) slope.Add(CreateHighRow(z));

    slope.Add(CreateHighRow(EDGE));
    Advance(slope, 0);
    var fall = new List<Row> { slope[^1] };
    const int STEPS = 24;
    for (var step = 1; step <= STEPS; step++) fall.Add(CreateFallRow(step / (float)STEPS));

    Advance(fall, slope[^1].Way);
    var pool = new List<Row>();
    for (var z = FOOT; z < END - 0.1f; z += 0.25f) pool.Add(CreateLowRow(z));

    pool.Add(CreateLowRow(END));
    Advance(pool, fall[^1].Way);
    // The pool also is behind the fall, where the coordinates go back from the ones of its foot.
    pool.Insert(0, CreateLowRow(ROCK) with { Way = fall[^1].Way - (FOOT - ROCK) * FALL_RATE });
    return new RiverParts(CreateMesh("Slope", slope, GetNormal(slope, 0), GetNormal(fall, 0)),
      CreateMesh("Fall", fall, GetNormal(fall, 0), GetNormal(fall, STEPS)),
      CreateMesh("Pool", pool, Vector3.UnitY, Vector3.UnitY));
  }

  /// <summary>Returns the meters from the middle to where the ground starts to go down to the water.</summary>
  private static float GetWidth(float z) {
    var away = (z - 0.8f) / 2.4f;
    return z < ROCK ? 1.4f : 1.5f + 2.1f * MathF.Exp(-away * away);
  }

  private static uint GetColor(float x, float z) {
    if (z is > EDGE and < ROCK) { return 0x8A7F78; }

    // The sand also is on the flat ground around the water, so its border does not have the steps of the squares.
    return (MathF.Abs(x - GetMiddle(z)) - GetWidth(z)) switch {
      > 0.85f => 0x7C9A5E,
      > -0.1f => 0xD9C08E,
      var _ => 0xB59A6C
    };
  }

  private static Row CreateHighRow(float z) {
    var near = Math.Clamp(1 - (EDGE - z) / 1.2f, 0, 1);
    // It gets as narrow as the fall, whose sides would be seen in front of the rock.
    return new Row(new Vector3(GetMiddle(z), TOP + (EDGE - z) * SLOPE - DOWN, z), near * 0.5f,
      float.Lerp(1, 0.6f, near), [-float.Lerp(1.9f, FALL_SIDE, near), float.Lerp(1.9f, FALL_SIDE, near)]);
  }

  /// <summary>Returns a part of the fall, from 0 at the edge to 1 at its foot, as something that is thrown falls.</summary>
  private static Row CreateFallRow(float part) {
    var height = float.Lerp(TOP, BOTTOM, part * part) - DOWN;
    return new Row(new Vector3(0, height, float.Lerp(EDGE, FOOT, part)), MathF.Min(1, 0.5f + part * 1.2f),
      float.Lerp(0.6f, FALL_RATE, MathF.Min(part * 4, 1)), [-FALL_SIDE, FALL_SIDE]);
  }

  private static Row CreateLowRow(float z) {
    var near = Math.Clamp(1 - (z - FOOT) / 2.4f, 0, 1);
    // Enough for the curve, where the rows turn and the pool is still wide.
    var side = GetWidth(z) + 0.85f;
    return new Row(new Vector3(GetMiddle(z), POOL_LEVEL, z), near, float.Lerp(1, FALL_RATE, near),
      [-side, -FALL_SIDE, FALL_SIDE, side]);
  }

  /// <summary>Gives each row how far the water went until it, which starts with the one of the first.</summary>
  private static void Advance(List<Row> rows, float way) {
    rows[0] = rows[0] with { Way = way };
    for (var index = 1; index < rows.Count; index++) {
      way += Vector3.Distance(rows[index - 1].Middle, rows[index].Middle) * (rows[index - 1].Rate + rows[index].Rate) /
             2;
      rows[index] = rows[index] with { Way = way };
    }
  }

  private static MeshData CreateMesh(string name, List<Row> rows, Vector3 first, Vector3 last) {
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    for (var index = 0; index < rows.Count; index++) {
      var row = rows[index];
      var normal = index == 0 ? first : index == rows.Count - 1 ? last : GetNormal(rows, index);
      // A curve turns the whole row, so the sides keep their distance to the middle.
      var along = GetDirection(rows, index);
      var across = Vector3.Normalize(new Vector3(along.Z, 0, -along.X));
      foreach (var side in row.Sides)
        vertices.Add(new MeshVertex(row.Middle + across * side, normal, new Vector4(1, 1, 1, row.Foam)) {
          TextureCoordinate = new Vector2(side, row.Way)
        });

      var columns = (uint)row.Sides.Length;
      if (index == 0) { continue; }

      for (var column = 1u; column < columns; column++) {
        var corner = (uint)index * columns + column;
        indices.AddRange([
          corner - columns - 1, corner - 1, corner, corner - columns - 1, corner, corner - columns
        ]);
      }
    }

    return new MeshData(name, [.. vertices], [.. indices]);
  }

  /// <summary>Returns to where the water goes at a row.</summary>
  private static Vector3 GetDirection(List<Row> rows, int index)
    => rows[Math.Min(index + 1, rows.Count - 1)].Middle - rows[Math.Max(index - 1, 0)].Middle;

  private static Vector3 GetNormal(List<Row> rows, int index) {
    var along = GetDirection(rows, index);
    return Vector3.Normalize(Vector3.Cross(along, new Vector3(along.Z, 0, -along.X)));
  }

  /// <summary>Vertices across the river.</summary>
  /// <param name="Middle">Where the middle is.</param>
  /// <param name="Foam">How much foam there is, which is the alpha of the vertices.</param>
  /// <param name="Rate">How much the coordinates grow in each meter. With less, the water is faster.</param>
  /// <param name="Sides">Meters from the middle to each vertex.</param>
  private sealed record Row(Vector3 Middle, float Foam, float Rate, float[] Sides) {
    /// <summary>Coordinate along the river.</summary>
    internal float Way { get; init; }
  }
}
