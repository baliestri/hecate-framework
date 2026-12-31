// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Collections.Immutable;
using System.Numerics;

namespace Prototype.Hd2d;

/// <summary>Everything that the village has and where it is. Positions are meters of the world, as X and Z.</summary>
public static class Village {
  /// <summary>How far from the center the fence is, to the four sides.</summary>
  public const float LIMIT = 12;

  /// <summary>Width of a street.</summary>
  public const float STREET = 3;

  /// <summary>Distance from the center of the arch to the center of each pillar.</summary>
  public const float ARCH_PILLAR = 1.9f;

  /// <summary>Height of the top of a roof.</summary>
  private const float ROOF_TOP = 4.6f;

  /// <summary>How far a roof goes beyond the walls.</summary>
  private const float ROOF_EDGE = 0.3f;

  /// <summary>Height of the top of the arch.</summary>
  private const float ARCH_TOP = 4.4f;

  /// <summary>Size of the walls of a house.</summary>
  private readonly static Vector3 _houseSize = new(5, 2.8f, 4);

  /// <summary>Size of the wall of stone.</summary>
  private readonly static Vector3 _wallSize = new(3, 2.6f, 0.4f);

  /// <summary>Size of each pillar of the arch. The top is over them, and is as deep.</summary>
  private readonly static Vector3 _pillarSize = new(0.8f, 3.2f, 0.8f);

  /// <summary>Center of the fire.</summary>
  public readonly static Vector2 Fire = new(4.6f, 3.6f);

  /// <summary>Center of the altar.</summary>
  private readonly static Vector2 _altar = new(8.5f, 7.5f);

  /// <summary>Where the character starts.</summary>
  public readonly static Vector2 Start = new(0, 1.2f);

  /// <summary>What vanishes while it hides the character.</summary>
  public static ImmutableArray<Building> Buildings { get; } = [
    CreateHouse(Model.Cottage, -6.5f, -6.5f), CreateHouse(Model.Workshop, 6.5f, -6.5f),
    CreateHouse(Model.Herbalist, -6.5f, 6.5f), CreateWall(4.6f, 2.4f), CreateArch(0, -9)
  ];

  /// <summary>The lamps, at the corners of the crossing.</summary>
  public static ImmutableArray<Vector2> Lamps { get; } =
    [new(-2.1f, -2.1f), new(2.1f, -2.1f), new(-2.1f, 2.1f), new(2.1f, 2.1f)];

  /// <summary>The ones who stand next to the fire, and where they look.</summary>
  public static ImmutableArray<(Vector2 Place, float Facing)> Villagers { get; } =
    [Watch(new Vector2(3.3f, 4.1f)), Watch(new Vector2(5.9f, 3.35f))];

  /// <summary>What stands in the village and never vanishes, because it is lower or thinner than a person.</summary>
  /// <remarks>It is made from the properties above, so it must come after them.</remarks>
  public static ImmutableArray<Prop> Props { get; } = [.. CreateProps()];

  /// <summary>What stops who walks.</summary>
  /// <remarks>It is made from the properties above, so it must come after them.</remarks>
  public static ImmutableArray<Obstacle> Obstacles { get; } = CreateObstacles();

  /// <summary>Whether the character can be at a point.</summary>
  public static bool IsFree(Vector2 place) {
    foreach (var obstacle in Obstacles)
      if (obstacle.GetDistance(place) < Walker.RADIUS) { return false; }

    return MathF.Abs(place.X) < LIMIT && MathF.Abs(place.Y) < LIMIT;
  }

  /// <summary>Returns a house with its center at a point. The houses have the same size, and other parts.</summary>
  public static Building CreateHouse(Model model, float x, float z) {
    var place = new Vector3(x, 0, z);
    var half = _houseSize / 2;
    var edge = new Vector3(half.X + ROOF_EDGE, 0, half.Z + ROOF_EDGE);
    var walls = Volume.CreateBox(place - half with { Y = 0 }, place + half with { Y = _houseSize.Y });
    var roof = Volume.CreateRoof(place - edge with { Y = -_houseSize.Y }, place + edge with { Y = ROOF_TOP });
    var ground = Obstacle.Rectangle(x, z, _houseSize.X, _houseSize.Z);
    return model switch {
      Model.Cottage => new Building(model, place, [walls, roof, Add(1, 3.3f, -1.2f, 1.6f, 5.25f, -0.6f)], [ground]),
      Model.Workshop => new Building(model, place, [
        walls, roof, Add(0.8f, 3.3f, -1.3f, 1.7f, 5.5f, -0.5f),
        Add(-2.35f, 1.95f, 2, 0.15f, 2.5f, 2.8f) // The awning.
      ], [ground, Obstacle.Rectangle(x - 1.15f, z + 2.3f, 1.9f, 0.6f)]), // The bench.
      Model.Herbalist => new Building(model, place, [
        walls, roof, Add(-0.3f, 0, 1.7f, 0.4f, 5.4f, 2.3f), Add(-2, 3, 0.4f, -0.8f, 4.5f, 1.9f) // The small window.
      ], [ground]),
      var _ => throw new ArgumentOutOfRangeException(nameof(model), model, "It is not a house.")
    };

    Volume Add(float left, float bottom, float back, float right, float top, float front) {
      return Volume.CreateBox(place + new Vector3(left, bottom, back), place + new Vector3(right, top, front));
    }
  }

  /// <summary>Returns a wall of stone with its center at a point.</summary>
  public static Building CreateWall(float x, float z) {
    var place = new Vector3(x, 0, z);
    return new Building(Model.Wall, place, [CreatePart(place, _wallSize)],
      [Obstacle.Rectangle(x, z, _wallSize.X, _wallSize.Z)]);
  }

  /// <summary>Returns an arch with its center at a point.</summary>
  public static Building CreateArch(float x, float z) {
    var place = new Vector3(x, 0, z);
    var side = new Vector3(ARCH_PILLAR, 0, 0);
    var top = new Vector3(ARCH_PILLAR * 2 + _pillarSize.X, ARCH_TOP - _pillarSize.Y, _pillarSize.Z);
    return new Building(Model.Arch, place, [
      CreatePart(place - side, _pillarSize), CreatePart(place + side, _pillarSize),
      CreatePart(place + new Vector3(0, _pillarSize.Y, 0), top)
    ], [
      Obstacle.Rectangle(x - ARCH_PILLAR, z, _pillarSize.X, _pillarSize.Z),
      Obstacle.Rectangle(x + ARCH_PILLAR, z, _pillarSize.X, _pillarSize.Z)
    ]);
  }

  /// <summary>A box that stands on a point.</summary>
  private static Volume CreatePart(Vector3 place, Vector3 size) {
    var half = size with { Y = 0 } / 2;
    return Volume.CreateBox(place - half, place + half with { Y = size.Y });
  }

  private static (Vector2 Place, float Facing) Watch(Vector2 place) {
    var direction = Fire - place;
    return (place, MathF.Atan2(direction.X, direction.Y));
  }

  private static IEnumerable<Prop> CreateProps() {
    foreach (var lamp in Lamps) {
      yield return new Prop(Model.Lamp, lamp);
      yield return new Prop(Model.LampLight, lamp);
    }

    yield return new Prop(Model.Fire, Fire);
    yield return new Prop(Model.Altar, _altar, 0.2f);
    yield return new Prop(Model.Crystal, _altar);
    yield return new Prop(Model.Barrel, new Vector2(9.5f, -4.85f));
    yield return new Prop(Model.Barrel, new Vector2(9.65f, -5.65f), 0.4f);
    yield return new Prop(Model.Barrel, new Vector2(3.45f, -5.3f), 1);
    yield return new Prop(Model.Crate, new Vector2(3.4f, -6.3f), 0.15f);
    yield return new Prop(Model.Crate, new Vector2(9.6f, -8.1f), -0.2f);
    yield return new Prop(Model.Barrel, new Vector2(-3.55f, 8.9f), 0.7f);
    const float PART = 2;
    for (var side = 0; side < 4; side++) {
      // The front of each part looks out of the village.
      var angle = side * MathF.PI / 2;
      var (sine, cosine) = MathF.SinCos(angle);
      var (outside, along) = (new Vector2(sine, cosine), new Vector2(cosine, -sine));
      yield return new Prop(Model.Gate, outside * LIMIT, angle);
      for (var index = 0; index < 10; index++) {
        // The two in the middle are the gate.
        var distance = (index < 5 ? index - 5.5f : index - 3.5f) * PART;
        yield return new Prop((side * 10 + index) % 7 == 3 ? Model.OldFence : Model.Fence,
          outside * LIMIT + along * distance, angle);
      }
    }
  }

  private static ImmutableArray<Obstacle> CreateObstacles() {
    var obstacles = new List<Obstacle>();
    foreach (var building in Buildings) obstacles.AddRange(building.Obstacles);

    foreach (var prop in Props)
      if (prop.Radius > 0) { obstacles.Add(Obstacle.Circle(prop.Place.X, prop.Place.Y, prop.Radius)); }

    foreach (var (place, _) in Villagers) obstacles.Add(Obstacle.Circle(place.X, place.Y, 0.3f));

    // Nobody reaches what is outside of the fence.
    foreach (var plant in Garden.Plants)
      if (plant.Radius > 0 &&
          MathF.Max(MathF.Abs(plant.Place.X), MathF.Abs(plant.Place.Y)) < LIMIT) {
        obstacles.Add(Obstacle.Circle(plant.Place.X, plant.Place.Y, plant.Radius));
      }

    const float THICKNESS = 1;
    const float MIDDLE = LIMIT + THICKNESS / 2;
    const float LENGTH = (LIMIT + THICKNESS) * 2;
    obstacles.Add(Obstacle.Rectangle(-MIDDLE, 0, THICKNESS, LENGTH));
    obstacles.Add(Obstacle.Rectangle(MIDDLE, 0, THICKNESS, LENGTH));
    obstacles.Add(Obstacle.Rectangle(0, -MIDDLE, LENGTH, THICKNESS));
    obstacles.Add(Obstacle.Rectangle(0, MIDDLE, LENGTH, THICKNESS));
    return [.. obstacles];
  }
}
