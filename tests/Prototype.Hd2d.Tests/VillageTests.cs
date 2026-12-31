// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Assets;
using Sylphie.Engine;

namespace Prototype.Hd2d.Tests;

public sealed class VillageTests {
  private readonly static ImageData _plants =
    ImageLoader.Load(Path.Combine(AppContext.BaseDirectory, Pictures.Files[Pictures.PLANTS]));

  /// <summary>The plants inside of the fence.</summary>
  private readonly static Plant[] _inside =
    [.. Garden.Plants.Where(plant => MathF.Max(MathF.Abs(plant.Place.X), MathF.Abs(plant.Place.Y)) < Village.LIMIT)];

  [Fact]
  public void TheCharacterStartsFree()
    => Assert.True(Village.IsFree(Village.Start));

  /// <summary>A lamp covers little, but not who has just arrived.</summary>
  [Fact]
  public void NoLampCoversTheStartInTheFourViews() {
    ICamera camera = new OrbitCamera();
    for (var turn = 0; turn < 4; turn++) {
      var right = new Vector2(camera.Right.X, camera.Right.Z);
      Assert.All(Village.Lamps.AsEnumerable(),
        lamp => Assert.True(MathF.Abs(Vector2.Dot(lamp - Village.Start, right)) > 0.6f, $"{lamp} covers the start."));
      camera.Turn(1);
      camera.Update(10);
    }
  }

  [Fact]
  public void HasWhatTheShowcaseNeeds() {
    Assert.Equal([Model.Cottage, Model.Workshop, Model.Herbalist, Model.Wall, Model.Arch],
      Village.Buildings.Select(building => building.Model));
    Assert.Equal((4, 2), (Village.Lamps.Length, Village.Villagers.Length));
    var props = Village.Props.CountBy(prop => prop.Model).ToDictionary();
    Assert.Equal((4, 4, 1, 1, 1),
      (props[Model.Lamp], props[Model.LampLight], props[Model.Fire], props[Model.Altar], props[Model.Crystal]));
    Assert.Equal((40, 4), (props[Model.Fence] + props[Model.OldFence], props[Model.Gate]));
  }

  /// <summary>Nobody stands inside of something, and each one looks at the fire.</summary>
  [Fact]
  public void TheVillagersLookAtTheFire()
    => Assert.All(Village.Villagers.AsEnumerable(), villager =>
    {
      var (sine, cosine) = MathF.SinCos(villager.Facing);
      var fire = Vector2.Normalize(Village.Fire - villager.Place);
      Assert.True(Vector2.Dot(new Vector2(sine, cosine), fire) > 0.999f);
      Assert.Single(Village.Obstacles.AsEnumerable(), obstacle => obstacle.GetDistance(villager.Place) < 0.3f);
    });

  /// <summary>The streets are free from one side of the fence to the other, also under the arch.</summary>
  [Fact]
  public void TheStreetsAreFree() {
    for (var along = -Village.LIMIT + 0.4f; along <= Village.LIMIT - 0.4f; along += 0.1f) {
      Assert.True(Village.IsFree(new Vector2(0, along)), $"{along} is not free along Z.");
      Assert.True(Village.IsFree(new Vector2(along, 0)), $"{along} is not free along X.");
    }
  }

  /// <summary>
  ///   A plant is as wide as its drawing in every view, so one that is too close to a wall would go through it.
  /// </summary>
  [Fact]
  public void NoPlantGoesThroughAWall() {
    foreach (var (kind, place, _) in _inside) {
      var half = GetBounds(kind).Width;
      foreach (var building in Village.Buildings.Where(building => building.Model is not Model.Arch))
        foreach (var obstacle in building.Obstacles)
          Assert.True(obstacle.GetDistance(place) > half, $"{kind} at {place} goes through the {building.Model}.");
    }
  }

  /// <summary>
  ///   Nothing seems to come from a machine: no two trees or bushes are in a line, or are the same when close.
  /// </summary>
  [Fact]
  public void ThePlantsAreNotInLines() {
    var large = _inside.Where(plant => plant.Radius > 0).ToArray();
    for (var first = 0; first < large.Length; first++)
      for (var second = 0; second < first; second++) {
        var (a, b) = (large[first], large[second]);
        var distance = Vector2.Abs(a.Place - b.Place);
        Assert.True(distance is { X: > 0.05f, Y: > 0.05f }, $"{a} is in a line with {b}.");
        Assert.False(distance.Length() < 6 && a with { Place = b.Place } == b, $"{a} is the same as {b}.");
      }
  }

  /// <summary>Who walks on a street, or stands next to the fire, touches no trunk.</summary>
  [Fact]
  public void NoPlantIsInTheWay() {
    foreach (var plant in _inside) {
      Assert.True(MathF.Min(MathF.Abs(plant.Place.X), MathF.Abs(plant.Place.Y)) > Village.STREET / 2 + plant.Radius,
        $"{plant} is on a street.");
      Assert.True(Vector2.Distance(plant.Place, Village.Fire) > 1.2f + plant.Radius, $"{plant} is at the fire.");
      Assert.All(Village.Villagers.AsEnumerable(),
        villager => Assert.True(Vector2.Distance(plant.Place, villager.Place) > 0.6f + plant.Radius));
    }
  }

  [Theory]
  [InlineData(-6.5f, -6.5f)]
  [InlineData(0, 12)]
  [InlineData(40, 0)]
  [InlineData(1.9f, -9)]
  public void KnowsWhatIsNotFree(float x, float z)
    => Assert.False(Village.IsFree(new Vector2(x, z)));

  /// <summary>
  ///   The background has a color that nobody chose, so the grass must fill the screen from every place.
  /// </summary>
  [Theory]
  [InlineData(4 / 3f)]
  [InlineData(16 / 9f)]
  [InlineData(21 / 9f)]
  [InlineData(9 / 16f)]
  public void OnlyTheGrassIsBehindEverything(float aspect) {
    const float GRASS = 60;
    foreach (var camera in new ICamera[] { new OrbitCamera(), new PerspectiveCamera() })
      foreach (var zoom in new[] { -100, 100 })
        for (var turn = 0; turn < 4; turn++) {
          camera.Turn(1);
          camera.Zoom(zoom);
          camera.Update(60);
          foreach (var (x, z) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) }) {
            camera.Target = new Vector3(x * Village.LIMIT, 1, z * Village.LIMIT);
            foreach (var corner in new[] { Vector2.Zero, Vector2.UnitX, Vector2.UnitY, Vector2.One }) {
              var place = Assert.NotNull(camera.GetRay(corner, aspect).HitPlane(0));
              Assert.True(MathF.Max(MathF.Abs(place.X), MathF.Abs(place.Z)) < GRASS,
                $"{camera.GetType().Name} sees {place} at the corner {corner}.");
            }
          }
        }
  }

  /// <summary>What is outside may be between the camera and the fence, so what is close to it must be low.</summary>
  [Fact]
  public void NothingOutsideHidesWhoWalksNextToTheFence() {
    var outside = Garden.Plants.Except(_inside).ToArray();
    Assert.InRange(outside.Length, 200, 700);
    Assert.All(outside, plant =>
    {
      var distance = MathF.Max(MathF.Abs(plant.Place.X), MathF.Abs(plant.Place.Y)) - Village.LIMIT;
      Assert.True(distance >= Garden.GetClearance(plant), $"{plant} is too close to the fence.");
    });
    Assert.All(Enum.GetValues<PlantKind>(), kind =>
    {
      // Seen from 30 degrees above, a drawing is taller by this.
      var height = GetBounds(kind).Height / MathF.Cos(MathF.PI / 6);
      Assert.InRange(new Plant(kind, Vector2.Zero).Height, height, height + 0.5f);
    });
  }

  /// <summary>A plant never vanishes, so none may hide who walks along a street for more than a second.</summary>
  [Fact]
  public void NoPlantHidesTheCharacterForLongOnAStreet() {
    ICamera camera = new OrbitCamera();
    for (var turn = 0; turn < 4; turn++) {
      foreach (var (direction, side) in
               from direction in new[] { Vector2.UnitX, Vector2.UnitY }
               from side in new[] { -1.4f, -0.7f, 0, 0.7f, 1.4f }
               select (direction, side)) {
        var (run, longest) = (0f, 0f);
        for (var along = -11.6f; along < 11.6f; along += 0.1f) {
          run = GetHiddenPart(direction * along + new Vector2(direction.Y, direction.X) * side, camera) > 0.9f
            ? run + 0.1f
            : 0;
          longest = MathF.Max(longest, run);
        }

        Assert.True(longest < Walker.SPEED, $"Hidden for {longest} m along {direction} in the view {turn}.");
      }

      camera.Turn(1);
      camera.Update(10);
    }
  }

  /// <summary>Returns how much of the body of a person a plant can hide, from 0 to 1.</summary>
  /// <remarks>On the screen, a drawing has 20 pixels in each meter to both sides.</remarks>
  private static float GetHiddenPart(Vector2 feet, ICamera camera) {
    var up = Vector3.Cross(camera.Direction, camera.Right);
    var place = new Vector3(feet.X, 0, feet.Y);
    var near = _inside.Select(plant => (Source: Pictures.GetPlant(plant.Kind), plant.IsMirrored,
        Offset: new Vector3(plant.Place.X, 0, plant.Place.Y) - place))
      .Where(plant => Vector3.Dot(plant.Offset, camera.Direction) > 0)
      .Select(plant => (plant.Source, plant.IsMirrored, Right: Vector3.Dot(plant.Offset, camera.Right) * 20,
        Up: Vector3.Dot(plant.Offset, up) * 20))
      .Where(plant => MathF.Abs(plant.Right) < 44 && plant.Up is > -92 and < 35).ToArray();
    if (near.Length == 0) { return 0; }

    var hidden = 0;
    for (var y = 0; y < 35; y++)
      for (var x = -8; x < 8; x++)
        if (Array.Exists(near, plant => IsDrawn(plant.Source, plant.IsMirrored, x - plant.Right, y - plant.Up))) {
          hidden++;
        }

    return hidden / (35 * 16f);
  }

  /// <summary>
  ///   Whether a drawing has something at a point, which goes to the right and up from its foot, in pixels.
  /// </summary>
  private static bool IsDrawn(RectangleF source, bool isMirrored, float right, float up) {
    var x = (int)MathF.Floor((isMirrored ? -right : right) + Pictures.PlantPixels.X / 2);
    var y = (int)MathF.Floor(Pictures.PlantPixels.Y - up);
    if (x < 0 ||
        y < 0 ||
        x >= Pictures.PlantPixels.X ||
        y >= Pictures.PlantPixels.Y) { return false; }

    var (left, top) = ((int)(source.X * _plants.Width), (int)(source.Y * _plants.Height));
    return _plants.Pixels[((top + y) * _plants.Width + left + x) * 4 + 3] > 0;
  }

  /// <summary>Returns how far a drawing goes to the side that it goes the most, and up, in meters.</summary>
  private static (float Width, float Height) GetBounds(PlantKind kind) {
    var (source, size) = (Pictures.GetPlant(kind), Pictures.PlantPixels / 2);
    var (width, height) = (0f, 0f);
    for (var y = 0; y < size.Y * 2; y++)
      for (var x = -size.X; x < size.X; x++)
        if (IsDrawn(source, false, x + 0.5f, y + 0.5f)) {
          (width, height) = (MathF.Max(width, MathF.Abs(x + 0.5f) + 0.5f), y + 1);
        }

    return (width / 20, height / 20);
  }
}
