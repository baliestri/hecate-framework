// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;
using Sylphie.Core;
using Sylphie.Graphics;

namespace Prototype.Lighting;

/// <summary>The shapes of the showcase and the ways of lighting them.</summary>
/// <remarks>It only writes to a frame, so everything here runs without a window.</remarks>
public sealed class LightingScene {
  /// <summary>Seconds that the sun takes to go around the shapes by day.</summary>
  public const float DAY_SECONDS = 60;

  /// <summary>Meters on each side of the ground of <see cref="LightPreset.Wide" />.</summary>
  public const float WIDE_SIDE = 60;

  /// <summary>Lamps of <see cref="LightPreset.Lamps" /> when no other number is asked for.</summary>
  public const int DEFAULT_LAMPS = 64;

  /// <summary>Seconds that the shapes of <see cref="LightPreset.Fade" /> take to vanish and come back.</summary>
  public const float FADE_SECONDS = 8;

  private const float LAMP_HEIGHT = 1.4f;
  private const float RING_RADIUS = 4.2f;

  private readonly static uint[] _nightColors =
    [0xFF4D4D, 0xFF9F40, 0xFFE14D, 0x66E066, 0x40D9D9, 0x4D7CFF, 0xA366FF, 0xFF66C4];

  private readonly static uint[] _columnColors = [0xC2543B, 0x3F7FBF, 0xE6E1D6, 0x5FD9B4, 0xD9A441];

  private readonly static Vector3[] _duskLamps = [new(-2, 2.1f, -5), new(4.5f, 2.1f, -1), new(-5.5f, 2.1f, -1)];

  private readonly MeshId _ball;
  private readonly MeshId _box;
  private readonly MeshId _bulb;
  private readonly MeshId _column;
  private readonly MeshId _ring;

  /// <summary>Creates the scene from the meshes of <see cref="CreateMeshes" />, in the same order.</summary>
  public LightingScene(IReadOnlyList<MeshId> meshes) {
    ArgumentNullException.ThrowIfNull(meshes);
    if (meshes.Count != 5) { throw new ArgumentException("The scene has five meshes.", nameof(meshes)); }

    (_box, _column, _ball, _bulb, _ring) = (meshes[0], meshes[1], meshes[2], meshes[3], meshes[4]);
  }

  /// <summary>Lamps that <see cref="LightPreset.Lamps" /> has.</summary>
  public int LampCount { get; init; } = DEFAULT_LAMPS;

  /// <summary>Opacity that the shapes of <see cref="LightPreset.Fade" /> keep, or null to follow the time.</summary>
  public float? Opacity { get; init; }

  /// <summary>Returns the target of the camera after a move over the screen, which stops at the end of the ground.</summary>
  /// <param name="target">Where the camera looks.</param>
  /// <param name="right">Direction of the right of the screen, along the ground.</param>
  /// <param name="move">Meters to the right and to the top of the screen.</param>
  public static Vector3 Move(Vector3 target, Vector3 right, Vector2 move) {
    var half = new Vector3(WIDE_SIDE / 2);
    var moved = target + right * move.X + Vector3.Cross(Vector3.UnitY, right) * move.Y;
    return Vector3.Clamp(moved, -half, half) with { Y = target.Y };
  }

  /// <summary>Returns the meshes to send to the renderer: a box, a column, a ball, a bulb that glows, and a ring.</summary>
  public static MeshData[] CreateMeshes()
    => [
      Shapes.CreateBox("Box"), Shapes.CreateColumn("Column", 32), Shapes.CreateBall("Ball", 16, 32, 0),
      Shapes.CreateBall("Bulb", 8, 16, 4), Shapes.CreateRing("Ring", 48, 24)
    ];

  /// <summary>Adds the shapes and the lights of a moment to the frame, which the caller clears.</summary>
  public void Fill(RenderFrame frame, LightPreset preset, float seconds) {
    ArgumentNullException.ThrowIfNull(frame);
    if (preset is LightPreset.Wide or LightPreset.Lamps) { AddColumns(frame); }
    else if (preset is LightPreset.Fade) { AddFading(frame, seconds); }
    else { AddShapes(frame); }

    switch (preset) {
      case LightPreset.Day:
        SetDay(frame, seconds);
        break;
      case LightPreset.Dusk:
        SetDusk(frame, seconds);
        break;
      case LightPreset.Night:
        SetNight(frame);
        AddRing(frame, seconds);
        break;
      case LightPreset.Wide or LightPreset.Fade:
        SetDay(frame, seconds + DAY_SECONDS / 4); // From the side of the screen, where the shadows are easier to see.
        break;
      case LightPreset.Lamps:
        SetNight(frame);
        AddLamps(frame, seconds);
        break;
      default:
        throw new ArgumentOutOfRangeException(nameof(preset), preset, "Not a preset.");
    }
  }

  /// <summary>Starts whole, vanishes in the middle, and comes back.</summary>
  private static float GetOpacity(float seconds)
    => (1 + MathF.Cos(MathF.Tau * seconds / FADE_SECONDS)) / 2;

  /// <summary>Adds what vanishes, and what does not and is behind it or in front of it.</summary>
  private void AddFading(RenderFrame frame, float seconds) {
    var opacity = Opacity ?? GetOpacity(seconds);
    AddGround(frame);
    // Between the ground and two walls, where the occlusion is strong.
    Place(frame, _box, new Vector3(2), new Vector3(-5.9f, 0, -5.9f), 0xC2543B, opacity);

    // A plane, with something behind it.
    Place(frame, _ball, new Vector3(1.4f), new Vector3(3.2f, 0.7f, -5.6f), 0xE8E8E8);
    Place(frame, _column, new Vector3(0.6f, 2.2f, 0.6f), new Vector3(4.6f, 0, -5.8f), 0xD9A441);
    Place(frame, _box, new Vector3(3.6f, 2.6f, 0.12f), new Vector3(3.8f, 0, -4), 0x3F7FBF, opacity);

    // A closed shape that hides a part of itself.
    Place(frame, _ring, new Vector3(3, 4, 3), new Vector3(-4.8f, 0, 4.4f), 0x5FD9B4, opacity);

    // Different meshes, one behind the other.
    Place(frame, _column, new Vector3(1.1f, 2.4f, 1.1f), new Vector3(-1.6f, 0, -1.6f), 0xC2543B, opacity);
    Place(frame, _box, new Vector3(1.2f, 1.6f, 1.2f), new Vector3(0, 0, 0), 0xD9A441, opacity);
    Place(frame, _ball, new Vector3(1.3f), new Vector3(1.5f, 0.65f, 1.5f), 0x3F7FBF, opacity);

    // Two that cross each other, with the same center.
    Place(frame, _box, new Vector3(2.6f, 1.2f, 0.6f), new Vector3(5, 0, 0.6f), 0x5FD9B4, opacity);
    Place(frame, _column, new Vector3(1.1f, 1.6f, 2.8f), new Vector3(5, 0, 0.6f), 0xC2543B, opacity);

    // Behind something opaque.
    Place(frame, _ball, new Vector3(1.6f), new Vector3(-5.4f, 0.8f, -0.6f), 0xD9A441, opacity);
    Place(frame, _column, new Vector3(0.7f, 2.2f, 0.7f), new Vector3(-4.4f, 0, 0.4f), 0xE6E1D6);

    // Something that glows.
    Place(frame, _bulb, new Vector3(0.9f), new Vector3(-0.6f, 0.6f, 4.6f), 0xFFB45A, opacity);

    // Copies of the same mesh, from large to small, that go from one side to the other.
    var move = MathF.Sin(seconds * 0.8f) / 2;
    for (var index = 0; index < 5; index++)
      Place(frame, _box, new Vector3(0.9f / (1 + index)), new Vector3(2 + index * 0.9f + move, 0, 5.4f), 0xA366FF,
        opacity);
  }

  /// <summary>Adds the ground and the two walls that the camera sees.</summary>
  private void AddGround(RenderFrame frame) {
    Place(frame, _box, new Vector3(14, 0.2f, 14), new Vector3(0, -0.2f, 0), 0x8C8F99);
    Place(frame, _box, new Vector3(0.3f, 3.4f, 14.3f), new Vector3(-7.15f, 0, -0.15f), 0xB9B4A8);
    Place(frame, _box, new Vector3(14, 3.4f, 0.3f), new Vector3(0, 0, -7.15f), 0xB9B4A8);
  }

  private void AddShapes(RenderFrame frame) {
    AddGround(frame);
    Place(frame, _box, new Vector3(1.2f, 3, 1.2f), new Vector3(-4.5f, 0, -4.5f), 0xC2543B);
    Place(frame, _box, new Vector3(3, 1, 1.5f), new Vector3(2.5f, 0, -3.5f), 0x3F7FBF);
    Place(frame, _column, new Vector3(0.7f, 2.6f, 0.7f), new Vector3(-5, 0, 1.5f), 0xE6E1D6);
    Place(frame, _column, new Vector3(0.7f, 2.6f, 0.7f), new Vector3(-5, 0, 4.5f), 0xE6E1D6);
    Place(frame, _box, new Vector3(0.9f, 0.5f, 4), new Vector3(-5, 2.6f, 3), 0xE6E1D6);
    Place(frame, _ball, new Vector3(1.6f), new Vector3(0.5f, 0.8f, 0.5f), 0xE8E8E8);
    Place(frame, _ball, new Vector3(0.8f), new Vector3(3, 0.4f, 2), 0x5FD9B4);
  }

  /// <summary>Adds columns of several heights and colors over the whole ground, and a tower taller than them.</summary>
  private void AddColumns(RenderFrame frame) {
    const int COUNT = 10;
    const float SPACE = WIDE_SIDE / COUNT;
    Place(frame, _box, new Vector3(WIDE_SIDE, 0.2f, WIDE_SIDE), new Vector3(0, -0.2f, 0), 0x8C8F99);
    Place(frame, _box, new Vector3(1.5f, 7, 1.5f), new Vector3(0, 0, -SPACE), 0xB9B4A8);
    for (var row = 0; row < COUNT; row++) {
      for (var column = 0; column < COUNT; column++) {
        var place = new Vector3(column - (COUNT - 1) / 2f, 0, row - (COUNT - 1) / 2f) * SPACE;
        var height = 1 + (row * 3 + column * 7) % 5 * 0.7f;
        Place(frame, _column, new Vector3(0.9f, height, 0.9f), place, _columnColors[(row + column * 2) % 5]);
        Place(frame, _ball, new Vector3(1), place + new Vector3(SPACE / 2, 0.5f, 0), 0xE8E8E8);
      }
    }
  }

  /// <summary>The sun goes around at 50° above the ground, and its shadows go with it.</summary>
  private static void SetDay(RenderFrame frame, float seconds) {
    var (sine, cosine) = MathF.SinCos(0.8f + MathF.Tau * seconds / DAY_SECONDS);
    var (height, reach) = MathF.SinCos(50 * MathF.PI / 180);
    frame.SunDirection = new Vector3(reach * sine, height, reach * cosine);
    frame.SunColor = new Vector3(1.6f, 1.25f, 0.9f);
    frame.AmbientSky = new Vector3(0.42f, 0.44f, 0.58f);
    frame.AmbientGround = new Vector3(0.3f, 0.21f, 0.16f);
  }

  /// <summary>A low sun makes long shadows, and three lamps on posts flicker.</summary>
  private void SetDusk(RenderFrame frame, float seconds) {
    frame.SunDirection = Vector3.Normalize(new Vector3(0.75f, 0.28f, 0.35f));
    frame.SunColor = new Vector3(1.9f, 0.85f, 0.35f);
    frame.AmbientSky = new Vector3(0.2f, 0.2f, 0.34f);
    frame.AmbientGround = new Vector3(0.16f, 0.1f, 0.08f);
    for (var index = 0; index < _duskLamps.Length; index++) {
      var position = _duskLamps[index];
      var flicker = 1 + 0.08f * MathF.Sin(seconds * 9 + index) + 0.05f * MathF.Sin(seconds * 23 + index * 2);
      Place(frame, _box, new Vector3(0.12f, position.Y, 0.12f), position with { Y = 0 }, 0x2B2B2B);
      AddLamp(frame, position, 0xFFB45A, 5 * flicker, 5.5f);
    }
  }

  /// <summary>Without the sun, nothing casts a shadow.</summary>
  private static void SetNight(RenderFrame frame) {
    frame.SunColor = Vector3.Zero;
    frame.AmbientSky = new Vector3(0.05f, 0.06f, 0.12f);
    frame.AmbientGround = new Vector3(0.03f, 0.03f, 0.04f);
  }

  /// <summary>Lamps of eight colors go around in a ring.</summary>
  private void AddRing(RenderFrame frame, float seconds) {
    for (var index = 0; index < _nightColors.Length; index++) {
      var (sine, cosine) = MathF.SinCos(MathF.Tau * index / _nightColors.Length + seconds * 0.25f);
      AddLamp(frame, new Vector3(RING_RADIUS * cosine, LAMP_HEIGHT, RING_RADIUS * sine), _nightColors[index], 6, 5);
    }
  }

  /// <summary>Lamps over the whole wide ground, each one going around its place.</summary>
  private void AddLamps(RenderFrame frame, float seconds) {
    var side = (int)MathF.Ceiling(MathF.Sqrt(LampCount));
    var space = WIDE_SIDE / side;
    for (var index = 0; index < LampCount; index++) {
      var (row, column) = Math.DivRem(index, side);
      var (sine, cosine) = MathF.SinCos(index + seconds * 0.5f);
      var place = new Vector3(column - (side - 1) / 2f, 0, row - (side - 1) / 2f) * space;
      AddLamp(frame, place + new Vector3(cosine * space * 0.15f, LAMP_HEIGHT, sine * space * 0.15f),
        _nightColors[(column + row * 3) % _nightColors.Length], 6, 5);
    }
  }

  private void AddLamp(RenderFrame frame, Vector3 position, uint rgb, float strength, float radius) {
    var color = LinearColor.FromRgb(rgb);
    frame.AddLight(new PointLight(position, radius, new Vector3(color.X, color.Y, color.Z) * strength));
    frame.AddInstance(_bulb,
      new MeshInstance(Matrix4x4.CreateScale(0.3f) * Matrix4x4.CreateTranslation(position), color));
  }

  private static void Place(RenderFrame frame, MeshId mesh, Vector3 size, Vector3 position, uint rgb, float opacity = 1)
    => frame.AddInstance(mesh,
      new MeshInstance(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(position),
        LinearColor.FromRgb(rgb) with { W = opacity }));
}
