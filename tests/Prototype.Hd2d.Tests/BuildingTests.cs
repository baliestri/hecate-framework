// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;
using Sylphie.Core;
using Sylphie.Engine;

namespace Prototype.Hd2d.Tests;

/// <summary>What is seen, what hides the character, and what stops them must agree.</summary>
public sealed class BuildingTests {
  private const float ASPECT = 16 / 9f;

  private readonly static ModelData _data = ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, Models.FILE));
  private readonly static MeshData[] _meshes = Models.Sort(_data);

  public static TheoryData<Model, bool> Buildings
    => new(
      from building in Village.Buildings
      from hasPerspective in new[] { false, true }
      select (building.Model, hasPerspective));

  public static TheoryData<Model> Solids
    => new([
      .. Village.Buildings.Select(building => building.Model), Model.Lamp, Model.Fire, Model.Altar, Model.Barrel,
      Model.Crate
    ]);

  /// <summary>Around each building, in the four views, what the volumes say is what the mesh does.</summary>
  [Theory]
  [MemberData(nameof(Buildings))]
  public void VanishesWhenItsMeshHidesTheCharacter(Model model, bool hasPerspective) {
    var building = Move(model);
    var triangles = GetTriangles(model);
    ICamera camera = hasPerspective ? new PerspectiveCamera() : new OrbitCamera();
    var places = (
      from x in Enumerable.Range(-8, 17)
      from z in Enumerable.Range(-8, 17)
      let place = new Vector2(x, z) * 0.75f
      where building.Obstacles.All(obstacle => obstacle.GetDistance(place) >= Walker.RADIUS)
      select new Vector3(place.X, 0, place.Y)).ToArray();
    var (hiding, free) = (0, 0);
    for (var turn = 0; turn < 4; turn++) {
      foreach (var feet in places) {
        camera.Target = feet + Vector3.UnitY;
        var occlusion = new Occlusion([building]);
        occlusion.Update(camera, ASPECT, feet, 0.1f);
        if (occlusion.IsHiding(0)) {
          hiding++;
          Assert.True(new[] { 0, 0.1f, 0.2f, 0.3f }.Any(margin => CountHidden(triangles, camera, feet, margin) > 0),
            $"The {model} vanishes for who is at {feet} in the view {turn}, and hides nothing.");
        }
        else {
          free++;
          Assert.True(CountHidden(triangles, camera, feet, 0) < 2,
            $"The {model} hides who is at {feet} in the view {turn}, and does not vanish.");
        }
      }

      camera.Turn(1);
      camera.Update(10);
    }

    Assert.True(hiding > 5 && free > 5, $"{hiding} {free}");
  }

  /// <summary>Who walks never goes through what is seen, and nothing that is not seen stops them.</summary>
  [Theory]
  [MemberData(nameof(Solids))]
  public void StopsWhoWalksWhereItIsSeen(Model model) {
    var obstacles = Village.Buildings.Any(building => building.Model == model)
      ? [.. Move(model).Obstacles]
      : new[] { Obstacle.Circle(0, 0, new Prop(model, Vector2.Zero).Radius) };
    var low = _meshes[(int)model].Vertices.Select(vertex => vertex.Position).Where(position => position.Y < 1.7f)
      .Select(position => new Vector2(position.X, position.Z)).ToArray();
    Assert.All(low, point => Assert.True(obstacles.Min(obstacle => obstacle.GetDistance(point)) < Walker.RADIUS,
      $"{point} can be inside of who walks."));
    foreach (var obstacle in obstacles)
      for (var side = 0; side < 4; side++) {
        var direction = new Vector2(side % 2 == 0 ? 1 : 0, side % 2) * (side < 2 ? 1 : -1);
        var edge = Vector2.Dot(obstacle.Center, direction) + Vector2.Dot(obstacle.Half, Vector2.Abs(direction)) +
                   obstacle.Radius;
        Assert.True(
          low.Where(point => obstacle.GetDistance(point) < 0.35f).Max(point => Vector2.Dot(point, direction)) >
          edge - 0.15f,
          $"{obstacle} stops who walks before the {model} on the side {direction}.");
      }
  }

  /// <summary>The glass is in the hole of a wall, looks out, and nothing of the house is over it.</summary>
  [Fact]
  public void EachWindowHasItsGlass() {
    var panes = Models.GetPanes(_data);
    var count = panes.CountBy(pane => pane.House).ToDictionary();
    Assert.Equal((4, 4, 3), (count[Model.Cottage], count[Model.Workshop], count[Model.Herbalist]));
    foreach (var (house, place, turn, size) in panes) {
      Assert.Equal(new Vector2(0.9f), size, (a, b) => Vector2.Distance(a, b) < 0.001f);
      var (right, outside) = (Vector3.Transform(Vector3.UnitX, turn), Vector3.Transform(Vector3.UnitZ, turn));
      Assert.True(Vector3.Dot(place with { Y = 0 }, outside) > 1.9f);
      var triangles = GetTriangles(house);
      foreach (var x in new[] { -0.22f, 0.22f })
        foreach (var y in new[] { -0.22f, 0.22f }) {
          var start = place + outside + right * x + new Vector3(0, y, 0);
          Assert.False(Hits(triangles, new Ray(start, -outside), 1.1f), $"Something of the {house} is over {place}.");
        }
    }
  }

  /// <summary>
  ///   Returns how many points of the character, from none to four, the triangles hide. A margin takes the points farther
  ///   from the middle of the body.
  /// </summary>
  private static int CountHidden(Vector3[][] triangles, ICamera camera, Vector3 feet, float margin) {
    var count = 0;
    foreach (var height in new[] { 1.1f - margin, 1.7f + margin })
      foreach (var side in new[] { -0.3f - margin, 0.3f + margin }) {
        var place = feet + new Vector3(0, height, 0) + camera.Right * side;
        var ray = camera.GetRay(Assert.NotNull(camera.Project(place, ASPECT)), ASPECT);
        if (Hits(triangles, ray, Vector3.Dot(place - ray.Origin, ray.Direction))) { count++; }
      }

    return count;
  }

  private static Building Move(Model model)
    => model switch {
      Model.Wall => Village.CreateWall(0, 0),
      Model.Arch => Village.CreateArch(0, 0),
      var _ => Village.CreateHouse(model, 0, 0)
    };

  private static Vector3[][] GetTriangles(Model model)
    => [
      .. _meshes[(int)model].Indices.Chunk(3)
        .Select(triangle => triangle.Select(index => _meshes[(int)model].Vertices[index].Position).ToArray())
    ];

  private static bool Hits(Vector3[][] triangles, Ray ray, float distance) {
    foreach (var corners in triangles) {
      var (first, second) = (corners[1] - corners[0], corners[2] - corners[0]);
      var cross = Vector3.Cross(ray.Direction, second);
      var size = Vector3.Dot(first, cross);
      // What is seen from behind is not drawn.
      if (size < 1e-7f) { continue; }

      var from = ray.Origin - corners[0];
      var u = Vector3.Dot(from, cross) / size;
      if (u is < 0 or > 1) { continue; }

      var other = Vector3.Cross(from, first);
      var v = Vector3.Dot(ray.Direction, other) / size;
      if (v < 0 ||
          u + v > 1) { continue; }

      var hit = Vector3.Dot(second, other) / size;
      if (hit > 0 &&
          hit < distance) { return true; }
    }

    return false;
  }
}
