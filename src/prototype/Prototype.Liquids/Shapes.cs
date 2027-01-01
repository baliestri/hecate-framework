// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Buffers.Binary;
using System.Numerics;
using Sylphie.Assets;
using Sylphie.Core;

namespace Prototype.Liquids;

/// <summary>Builds the meshes and the images of the showcase in code, so that it needs no file.</summary>
public static class Shapes {
  /// <summary>Meters of each side of the ground.</summary>
  public const float GROUND_SIDE = 28;

  /// <summary>Meters of each square of the ground, which has one color.</summary>
  private const float CELL = 0.25f;

  private const uint GRASS = 0x7C9A5E;
  private const uint SAND = 0xD9C08E;
  private const uint SILT = 0xB59A6C;

  /// <summary>A bird that stands on long legs. Each letter is a pixel of a color, and a dot is none.</summary>
  private readonly static string[] _bird = [
    "...ww.......", "..wkwoo.....", "...ww.......", "...ww.......", "...ww.......", "...www......", "...wwwwgg...",
    "...wwwwwggg.", "....wwwwwggk", ".....wwww...", "......b.b...", "......b.b...", "......b.b...", "......b.b...",
    "......b.b...", "......b.b..."
  ];

  private readonly static string[] _reeds = [
    "...b........", "...b.....b..", "...b..l..b..", "...b..l..b..", ".l.d..l..b.l", ".l.d..d..d.l", ".l.d..d..d.l",
    ".l.d.ld..d.d", ".d.d.ld.ld.d", ".d.d.ld.ld.d", ".d.d.dd.ld.d", ".d.dldd.dd.d", ".d.dldd.dd.d", ".d.d.dd.dd.d",
    "...d.dd.dd..", "...d..d..d.."
  ];

  private readonly static (Vector3 Normal, Vector3 Right, Vector3 Up)[] _faces = [
    (Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ), (-Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY),
    (Vector3.UnitY, Vector3.UnitZ, Vector3.UnitX), (-Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ),
    (Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY), (-Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX)
  ];

  /// <summary>Returns the height of the ground of the pond, which is close to zero around it.</summary>
  public static float GetHeight(float x, float z) {
    var angle = MathF.Atan2(z, x);
    var edge = 6.4f + 0.7f * MathF.Sin(angle * 3 + 0.6f) + 0.4f * MathF.Sin(angle * 5);
    var deep = Math.Clamp((edge - new Vector2(x, z).Length()) / edge * 2.2f, 0, 1);
    // A place of shallow water, away from the shore.
    var shoal = 1.05f * MathF.Exp(-new Vector2(x - 2.4f, z + 1.2f).LengthSquared() / 0.9f);
    return shoal * Math.Clamp(deep * 2, 0, 1) - 1.5f * deep * deep * (3 - 2 * deep);
  }

  /// <summary>Creates the ground of the pond.</summary>
  public static MeshData CreateGround()
    => CreateGround("Ground", GetHeight, (x, z) => GetHeight(x, z) switch {
      > -0.03f => GRASS,
      > -0.7f => SAND,
      var _ => SILT
    });

  /// <summary>Creates a ground with one color for each square.</summary>
  /// <param name="name">Name of the mesh.</param>
  /// <param name="getHeight">Gives the height of a place.</param>
  /// <param name="getColor">Gives the color of the square that has its middle in a place.</param>
  internal static MeshData CreateGround(string name, Func<float, float, float> getHeight,
    Func<float, float, uint> getColor) {
    const int COUNT = (int)(GROUND_SIDE / CELL);
    var vertices = new List<MeshVertex>(COUNT * COUNT * 4);
    var indices = new List<uint>(COUNT * COUNT * 6);
    var random = new Random(5);
    for (var row = 0; row < COUNT; row++) {
      for (var column = 0; column < COUNT; column++) {
        var (x, z) = (column * CELL - GROUND_SIDE / 2, row * CELL - GROUND_SIDE / 2);
        // With no emission.
        var color = LinearColor.FromRgb(getColor(x + CELL / 2, z + CELL / 2));
        color = (color * float.Lerp(0.86f, 1.1f, random.NextSingle())) with { W = 0 };
        var first = (uint)vertices.Count;
        vertices.AddRange([
          CreatePoint(x, z), CreatePoint(x, z + CELL), CreatePoint(x + CELL, z + CELL), CreatePoint(x + CELL, z)
        ]);
        indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);

        MeshVertex CreatePoint(float pointX, float pointZ) {
          const float STEP = 0.1f;
          var place = new Vector3(pointX, getHeight(pointX, pointZ), pointZ);
          // A rock is flat, and what is above and below it does not look to its side.
          const float ROCK = 1;
          if (MathF.Abs(getHeight(x, z + CELL) - getHeight(x, z)) > ROCK) {
            return new MeshVertex(place, Vector3.UnitZ, color);
          }

          var across = getHeight(pointX - STEP, pointZ) - getHeight(pointX + STEP, pointZ);
          var along = getHeight(pointX, pointZ - STEP) - getHeight(pointX, pointZ + STEP);
          var slope = new Vector3(across, 2 * STEP, MathF.Abs(along) > ROCK ? 0 : along);
          return new MeshVertex(place, Vector3.Normalize(slope), color);
        }
      }
    }

    return new MeshData(name, [.. vertices], [.. indices]);
  }

  /// <summary>Creates a flat square that is seen from above, with meters as its coordinates.</summary>
  public static MeshData CreateSurface(float side) {
    var end = side / 2;
    return new MeshData("Surface", [At(-end, -end), At(-end, end), At(end, end), At(end, -end)], [0, 1, 2, 0, 2, 3]);

    static MeshVertex At(float x, float z) {
      return new MeshVertex(new Vector3(x, 0, z), Vector3.UnitY, new Vector4(1, 1, 1, 0)) {
        TextureCoordinate = new Vector2(x, z)
      };
    }
  }

  /// <summary>Creates a white cube of one meter that stands on the ground, with flat faces.</summary>
  /// <param name="emission">Light of its own, which is only seen on it.</param>
  public static MeshData CreateBox(float emission = 0) {
    var color = new Vector4(1, 1, 1, emission);
    var vertices = new List<MeshVertex>();
    var indices = new List<uint>();
    foreach (var (normal, right, up) in _faces) {
      var first = (uint)vertices.Count;
      var middle = new Vector3(0, 0.5f, 0) + normal * 0.5f;
      vertices.Add(new MeshVertex(middle - right * 0.5f - up * 0.5f, normal, color));
      vertices.Add(new MeshVertex(middle + right * 0.5f - up * 0.5f, normal, color));
      vertices.Add(new MeshVertex(middle + right * 0.5f + up * 0.5f, normal, color));
      vertices.Add(new MeshVertex(middle - right * 0.5f + up * 0.5f, normal, color));
      indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
    }

    return new MeshData("Box", [.. vertices], [.. indices]);
  }

  /// <summary>Draws the bird.</summary>
  public static ImageData CreateBird()
    => Paint(_bird);

  /// <summary>Draws the plants that grow in the water.</summary>
  public static ImageData CreateReeds()
    => Paint(_reeds);

  /// <summary>Draws dark plates with bright cracks between them. It repeats itself with no edge.</summary>
  public static ImageData CreateCrust() {
    const int SIDE = 80;
    const int PLATES = 22;
    var random = new Random(4);
    var plates = new Vector2[PLATES];
    foreach (ref var plate in plates.AsSpan()) plate = new Vector2(random.NextSingle(), random.NextSingle()) * SIDE;

    var pixels = new byte[SIDE * SIDE * 4];
    for (var row = 0; row < SIDE; row++) {
      for (var column = 0; column < SIDE; column++) {
        // A crack is where the two closest plates are at about the same distance.
        var (first, second) = (float.MaxValue, float.MaxValue);
        foreach (var plate in plates) {
          var apart = Vector2.Abs(plate - new Vector2(column, row));
          var distance = Vector2.Min(apart, new Vector2(SIDE) - apart).Length();
          if (distance < first) { (first, second) = (distance, first); }
          else if (distance < second) { second = distance; }
        }

        var color = (second - first) switch {
          < 1.2f => 0xFFEC96u,
          < 2.4f => 0xFF962Cu,
          < 3.4f => 0xAA3414u,
          var _ => 0x2C141Au
        };
        BinaryPrimitives.WriteUInt32BigEndian(pixels.AsSpan((row * SIDE + column) * 4, 4), color << 8 | 0xFF);
      }
    }

    return new ImageData(SIDE, SIDE, pixels);
  }

  /// <summary>Draws a circle that vanishes away from its center.</summary>
  public static ImageData CreatePuff() {
    const int SIDE = 32;
    var pixels = new byte[SIDE * SIDE * 4];
    pixels.AsSpan().Fill(255);
    for (var row = 0; row < SIDE; row++) {
      for (var column = 0; column < SIDE; column++) {
        var place = new Vector2(column + 0.5f, row + 0.5f) / (SIDE / 2f) - Vector2.One;
        var alpha = MathF.Pow(Math.Clamp(1 - place.Length(), 0, 1), 1.5f);
        pixels[(row * SIDE + column) * 4 + 3] = (byte)(alpha * 255);
      }
    }

    return new ImageData(SIDE, SIDE, pixels);
  }

  private static ImageData Paint(string[] rows) {
    var (width, height) = (rows[0].Length, rows.Length);
    var pixels = new byte[width * height * 4];
    for (var row = 0; row < height; row++) {
      for (var column = 0; column < width; column++) {
        if (rows[row][column] is '.') { continue; }

        var color = rows[row][column] switch {
          'w' => 0xF2EEE4u,
          'g' => 0xA9B4BCu,
          'k' => 0x2E2A33u,
          'o' => 0xE39A3Bu,
          'b' => 0x7A5230u,
          'l' => 0x8DB04Eu,
          var _ => 0x557A38u
        };
        var pixel = pixels.AsSpan((row * width + column) * 4, 4);
        BinaryPrimitives.WriteUInt32BigEndian(pixel, color << 8 | 0xFF);
      }
    }

    return new ImageData(width, height, pixels);
  }
}
