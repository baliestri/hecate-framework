// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Collections.Immutable;
using System.Numerics;

namespace Prototype.Hd2d;

/// <summary>What grows in the village and around it.</summary>
public static class Garden {
  /// <summary>How far the trees go, which is beyond what the camera sees at the fence with a common window.</summary>
  private const float END = 30;

  /// <summary>
  ///   How far the ground is hidden behind each meter of something high, for a camera that looks down by 30 degrees.
  /// </summary>
  private const float SHADE = 1.7321f;

  /// <summary>Height up to which someone may be hidden while walking next to the fence, in meters.</summary>
  private const float KNEES = 0.6f;

  private const int SEED = 15;
  private const int TRIES = 5000;

  /// <summary>What can grow outside of the fence. The ones that are here twice are more common.</summary>
  private readonly static PlantKind[] _wild = [
    PlantKind.FirstOak, PlantKind.FirstOak, PlantKind.SecondOak, PlantKind.Birch, PlantKind.Pine, PlantKind.Pine,
    PlantKind.BluePine, PlantKind.YoungOak, PlantKind.YoungPine, PlantKind.Bush, PlantKind.WideBush, PlantKind.Berries,
    PlantKind.Fern, PlantKind.Grass, PlantKind.Grass, PlantKind.Reeds, PlantKind.Poppies, PlantKind.Daisies
  ];

  /// <summary>Everything that grows. What is inside of the fence comes first.</summary>
  public static ImmutableArray<Plant> Plants { get; } = [.. CreateInside(), .. CreateOutside()];

  /// <summary>Returns how far beyond the fence a plant must be to never hide who walks next to it.</summary>
  /// <remarks>
  ///   A plant never vanishes, and what is outside may be in front of the camera in one of the four views.
  /// </remarks>
  public static float GetClearance(Plant plant)
    => MathF.Max(0.8f, (plant.Height - KNEES) * SHADE);

  /// <summary>
  ///   What is inside of the fence, where each place was chosen. Two of a kind that are close are mirrors.
  /// </summary>
  private static Plant[] CreateInside()
    => [
      // Around the cottage.
      new(PlantKind.FirstOak, new Vector2(-10.9f, -4.1f)), new(PlantKind.SecondOak, new Vector2(-6.1f, -10.5f)),
      new(PlantKind.Pine, new Vector2(-9.7f, -10.8f)), new(PlantKind.BluePine, new Vector2(-3.3f, -10.6f), true),
      new(PlantKind.Bush, new Vector2(-10.1f, -6.9f)), new(PlantKind.Berries, new Vector2(-9.05f, -2.95f)),
      new(PlantKind.WideBush, new Vector2(-10.55f, -8.9f), true), new(PlantKind.Bush, new Vector2(-2.75f, -5.3f), true),
      new(PlantKind.Daisies, new Vector2(-6.3f, -3.85f)), new(PlantKind.Poppies, new Vector2(-8.35f, -3.75f)),
      new(PlantKind.Lavender, new Vector2(-5.1f, -3.65f)), new(PlantKind.Daisies, new Vector2(-10.3f, -2.2f), true),
      new(PlantKind.Poppies, new Vector2(-2.35f, -3.9f), true), new(PlantKind.Grass, new Vector2(-9.7f, -3.9f)),
      new(PlantKind.Grass, new Vector2(-6.35f, -2.35f)), new(PlantKind.Fern, new Vector2(-2.2f, -6.7f), true),
      new(PlantKind.Grass, new Vector2(-11.2f, -5.9f), true), new(PlantKind.Daisies, new Vector2(-3.1f, -7.2f)),
      new(PlantKind.Fern, new Vector2(-7.7f, -10.2f)),
      // Around the workshop, where less grows.
      new(PlantKind.Birch, new Vector2(2.85f, -10.75f)), new(PlantKind.Pine, new Vector2(10.6f, -10.45f), true),
      new(PlantKind.YoungPine, new Vector2(7.9f, -10.9f)), new(PlantKind.WideBush, new Vector2(4.9f, -10.3f)),
      new(PlantKind.Berries, new Vector2(3.1f, -3.1f), true), new(PlantKind.Fern, new Vector2(9.2f, -9.4f), true),
      new(PlantKind.Daisies, new Vector2(2.4f, -4.6f)), new(PlantKind.Grass, new Vector2(2.3f, -7.3f)),
      new(PlantKind.Poppies, new Vector2(4.8f, -2.3f)), new(PlantKind.Grass, new Vector2(9.3f, -3.1f), true),
      new(PlantKind.Grass, new Vector2(11.1f, -6.9f)),
      // The garden of the herbalist.
      new(PlantKind.SecondOak, new Vector2(-10.95f, 3.05f), true), new(PlantKind.YoungOak, new Vector2(-10.35f, 10.7f)),
      new(PlantKind.YoungPine, new Vector2(-3.4f, 11.05f)), new(PlantKind.Bush, new Vector2(-7.9f, 2.85f)),
      new(PlantKind.Poppies, new Vector2(-6.4f, 2.3f), true), new(PlantKind.Grass, new Vector2(-3.3f, 2.6f)),
      new(PlantKind.Daisies, new Vector2(-4.9f, 3.3f), true), new(PlantKind.Grass, new Vector2(-2.3f, 4.6f), true),
      new(PlantKind.Lavender, new Vector2(-5.1f, 9.5f)), new(PlantKind.Lavender, new Vector2(-3.05f, 7.75f), true),
      new(PlantKind.Poppies, new Vector2(-6.9f, 9.65f)), new(PlantKind.Berries, new Vector2(-8.6f, 10.05f)),
      new(PlantKind.Daisies, new Vector2(-7.95f, 9.4f), true), new(PlantKind.Fern, new Vector2(-2.75f, 5.35f)),
      new(PlantKind.Lavender, new Vector2(-6, 10.25f), true), new(PlantKind.WideBush, new Vector2(-10.7f, 7.6f)),
      new(PlantKind.Reeds, new Vector2(-10.1f, 5.6f)), new(PlantKind.Fern, new Vector2(-9.6f, 8.7f), true),
      // Between the fire and the altar.
      new(PlantKind.FirstOak, new Vector2(10.75f, 4.5f), true),
      new(PlantKind.YoungOak, new Vector2(3.35f, 9.95f), true),
      new(PlantKind.Bush, new Vector2(2.75f, 6.6f)), new(PlantKind.WideBush, new Vector2(10.45f, 10.5f), true),
      new(PlantKind.Daisies, new Vector2(7.1f, 2.6f)), new(PlantKind.Grass, new Vector2(2.4f, 5.2f)),
      new(PlantKind.Poppies, new Vector2(5.8f, 8.1f), true), new(PlantKind.Lavender, new Vector2(6.9f, 9.3f)),
      new(PlantKind.Reeds, new Vector2(8.7f, 11.1f), true), new(PlantKind.Fern, new Vector2(10.9f, 6.1f)),
      new(PlantKind.Grass, new Vector2(4.3f, 7.4f), true), new(PlantKind.Grass, new Vector2(7.6f, 5.3f))
    ];

  /// <summary>Low plants next to the fence, and trees behind them, always at the same places.</summary>
  private static List<Plant> CreateOutside() {
    var random = new Random(SEED);
    var plants = new List<Plant>();
    for (var index = 0; index < TRIES; index++) {
      var place = new Vector2(Next(), Next());
      var plant = new Plant(_wild[random.Next(_wild.Length)], place, random.Next(2) == 0);
      var (far, near) = (MathF.Max(MathF.Abs(place.X), MathF.Abs(place.Y)),
        MathF.Min(MathF.Abs(place.X), MathF.Abs(place.Y)));
      // The streets go on for a while.
      if (far < Village.LIMIT + GetClearance(plant) ||
          far < Village.LIMIT + 6 && near < Village.STREET) { continue; }

      var space = plant.Height > 2 ? 2.4f : 1.5f;
      if (plants.TrueForAll(other => Vector2.Distance(other.Place, place) > space)) { plants.Add(plant); }
    }

    return plants;

    float Next() {
      return (random.NextSingle() * 2 - 1) * END;
    }
  }
}
