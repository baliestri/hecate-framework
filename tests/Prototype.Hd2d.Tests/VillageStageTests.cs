// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Hd2d.Tests;

public sealed class VillageStageTests {
  private const float ASPECT = 16 / 9f;

  private readonly static Pane[] _panes =
    Models.GetPanes(ModelLoader.Load(Path.Combine(AppContext.BaseDirectory, Models.FILE)));

  private readonly RenderFrame _frame = new();

  /// <summary>The first one is the character, and the others are the villagers.</summary>
  [Fact]
  public void EveryoneIsThereInTheFourViews() {
    var camera = new OrbitCamera();
    var stage = Create(Vector2.Zero, 0);
    for (var turn = 0; turn < 4; turn++) {
      Show(stage, camera);
      var drawn = _frame.Billboards.ToArray().Where(billboard => billboard.Facing is BillboardFacing.Upright).ToArray();
      Assert.Equal(1 + Village.Villagers.Length + Garden.Plants.Length, drawn.Length);
      Assert.Equal(Vector3.Zero, drawn[0].Position);
      camera.Turn(1);
      camera.Update(10);
    }
  }

  /// <summary>Who looks to the left of the screen is the mirror of who looks to the right.</summary>
  [Fact]
  public void MirrorsWhoLooksToTheLeft() {
    var camera = new OrbitCamera();
    Show(Create(Vector2.Zero, camera.Yaw + MathF.PI / 2), camera);
    var right = GetPeople()[0].Source;
    Show(Create(Vector2.Zero, camera.Yaw - MathF.PI / 2), camera);
    var left = GetPeople()[0].Source;
    Assert.True(right.Width > 0);
    Assert.Equal(Pictures.Mirror(right), left);
  }

  /// <summary>
  ///   The legs move only while the player moves the character, and the villagers have their own drawings.
  /// </summary>
  [Fact]
  public void WalksWhileThePlayerMoves() {
    var camera = new OrbitCamera();
    var stage = Create(Vector2.Zero, camera.Yaw);
    Show(stage, camera);
    Assert.Equal(Pictures.GetStand(Person.Walker, View.Front).Sample(0), GetPeople()[0].Source);
    Assert.Equal((new ImageId(0), new ImageId(1)), (GetPeople()[0].Image, GetPeople()[1].Image));
    var walk = Pictures.GetWalk(View.Front);
    Show(stage, camera, -Vector2.UnitY);
    Assert.Equal(walk.Sample(0), GetPeople()[0].Source);
    for (var frame = 0; frame < 12; frame++) Show(stage, camera, -Vector2.UnitY);

    Assert.Equal(walk.Sample(0.2f), GetPeople()[0].Source);
    Show(stage, camera);
    Assert.Equal(Pictures.GetStand(Person.Walker, View.Front).Sample(0), GetPeople()[0].Source);
  }

  [Fact]
  public void ThePlantsAreThere() {
    var camera = new OrbitCamera();
    Show(Create(Vector2.Zero, 0), camera);
    var drawn = _frame.Billboards.ToArray().Where(billboard => billboard.Image == new ImageId(Pictures.PLANTS))
      .Select(billboard => new Vector2(billboard.Position.X, billboard.Position.Z));
    Assert.Equal(Garden.Plants.Select(plant => plant.Place), drawn);
  }

  /// <summary>
  ///   What is left of a house and of its glass is the same part, so none of them appears without the other.
  /// </summary>
  [Fact]
  public void TheGlassVanishesWithItsHouse() {
    var camera = new OrbitCamera();
    var house = Village.Buildings[0];
    var away = Vector3.Normalize(camera.Direction with { Y = 0 }) * -3.2f;
    var stage = Create(new Vector2(house.Place.X + away.X, house.Place.Z + away.Z), 0);
    Show(stage, camera);
    var full = GetGlass(house.Model);
    Assert.All(full, glass => Assert.True(glass is { Facing: BillboardFacing.Fixed, Cutoff: 0, CastsShadow: false }));
    for (var frame = 0; frame < 120; frame++) Show(stage, camera);

    var least = GetGlass(house.Model);
    var other = GetGlass(Model.Workshop);
    Assert.All(least.Zip(full), pair => Assert.True(pair.First.Color.W < pair.Second.Color.W * 0.5f));
    Assert.All(least.Zip(other),
      pair => Assert.Equal(pair.Second.Color.W * Occlusion.LEAST_OPACITY, pair.First.Color.W, 0.0001f));
  }

  /// <summary>Without its walls, the light of a house would fall on the grass around it.</summary>
  [Fact]
  public void TheLightOfAHouseVanishesWithIt() {
    var camera = new OrbitCamera();
    var house = Village.Buildings[0].Place;
    var away = Vector3.Normalize(camera.Direction with { Y = 0 }) * -3.2f;
    var stage = Create(new Vector2(house.X + away.X, house.Z + away.Z), 0);
    stage.IsNight = true;
    Show(stage, camera);
    var (light, glass) = (GetLight(), GetGlass(Model.Cottage)[0].Emission);
    for (var frame = 0; frame < 120; frame++) Show(stage, camera);

    Assert.InRange(GetLight() / light, 0.01f, 0.1f);
    Assert.InRange(GetGlass(Model.Cottage)[0].Emission / glass, 0.01f, 0.4f);

    float GetLight() {
      return Assert.Single(_frame.Lights.ToArray(),
        lamp => Vector3.Distance(lamp.Position with { Y = 0 }, house) < 1).Color.X;
    }
  }

  [Fact]
  public void WhatShinesIsBrighterAtNight() {
    var camera = new OrbitCamera();
    var stage = Create(Vector2.Zero, 0);
    Show(stage, camera);
    var day = GetGlass(Model.Cottage)[0].Emission;
    stage.IsNight = true;
    Show(stage, camera);
    Assert.True(GetGlass(Model.Cottage)[0].Emission > day);
  }

  [Fact]
  public void TheCameraArrivesAtTheCharacter() {
    ICamera camera = new OrbitCamera { Target = new Vector3(5, 1, 5) };
    var stage = Create(Vector2.Zero, 0);
    for (var frame = 0; frame < 120; frame++) stage.Update(Vector2.Zero, camera, ASPECT, 1 / 60f);

    Assert.True(Vector3.Distance(stage.Target, camera.Target) < 0.01f);
  }

  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void AFrameAllocatesNothing(bool isNight) {
    var camera = new OrbitCamera();
    var stage = Create(Vector2.Zero, 0);
    stage.IsNight = isNight;
    for (var frame = 0; frame < 200; frame++) Show(stage, camera);

    var before = GC.GetAllocatedBytesForCurrentThread();
    for (var frame = 0; frame < 100; frame++) Show(stage, camera);

    Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
  }

  private static VillageStage Create(Vector2 place, float facing)
    => new([.. Enum.GetValues<Model>().Select(model => new MeshId((int)model))], _panes,
      [new ImageId(0), new ImageId(1), new ImageId(2)], new Walker(place, facing));

  private Billboard[] GetPeople()
    => [
      .. _frame.Billboards.ToArray()
        .Where(billboard => billboard.Image is { } image && image != new ImageId(Pictures.PLANTS))
    ];

  private Billboard[] GetGlass(Model house) {
    var place = Village.Buildings.Single(building => building.Model == house).Place;
    return [
      .. _frame.Billboards.ToArray().Where(billboard => billboard.Facing is BillboardFacing.Fixed &&
                                                        Vector3.Distance(billboard.Position, place) < 4)
    ];
  }

  private void Show(VillageStage stage, ICamera camera, Vector2 stick = default) {
    stage.Update(stick, camera, ASPECT, 1 / 60f);
    _frame.Clear();
    _frame.View = camera.View;
    _frame.Projection = camera.GetProjection(ASPECT);
    stage.Fill(_frame, camera);
  }
}
