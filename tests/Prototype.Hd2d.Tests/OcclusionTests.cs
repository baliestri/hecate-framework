// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;

namespace Prototype.Hd2d.Tests;

public sealed class OcclusionTests {
  private const float ASPECT = 16 / 9f;

  /// <summary>A house of the size of the ones of the village, a wall at the side, and an arch far from both.</summary>
  private readonly static Building[] _buildings = [
    Village.CreateHouse(Model.Cottage, 0, 0), Village.CreateWall(0, 6), Village.CreateArch(30, 0)
  ];

  private readonly Occlusion _occlusion = new(_buildings);

  /// <summary>Every case, in the four views and with both cameras.</summary>
  public static TheoryData<bool, int> Cameras
    => new(
      from hasPerspective in new[] { false, true }
      from turns in Enumerable.Range(0, 4)
      select (hasPerspective, turns));

  [Theory]
  [MemberData(nameof(Cameras))]
  public void WhatIsBehindAHouseMakesItVanish(bool hasPerspective, int turns) {
    var camera = CreateCamera(hasPerspective, turns);
    var away = GetAway(camera);
    Update(camera, away * 3.6f);
    Assert.True(_occlusion.IsHiding(0));
    Update(camera, away * -3.6f);
    Assert.False(_occlusion.IsHiding(0));
    Update(camera, camera.Right * 5);
    Assert.False(_occlusion.IsHiding(0));
    // So far behind it that it is seen over the roof.
    Update(camera, away * 14);
    Assert.False(_occlusion.IsHiding(0));
  }

  [Theory]
  [MemberData(nameof(Cameras))]
  public void AnArchHidesWhoIsBehindAPillarAndNotWhoIsInFront(bool hasPerspective, int turns) {
    var camera = CreateCamera(hasPerspective, turns);
    var away = GetAway(camera);
    var pillar = new Vector3(30 + Village.ARCH_PILLAR, 0, 0);
    Update(camera, pillar + away);
    Assert.True(_occlusion.IsHiding(2));
    Update(camera, pillar - away);
    Assert.False(_occlusion.IsHiding(2));
  }

  /// <summary>Under the arch, its top is above the head and does not cover it.</summary>
  [Theory]
  [MemberData(nameof(Cameras))]
  public void WhoComesOutOfTheArchToTheCameraIsSeen(bool hasPerspective, int turns) {
    var camera = CreateCamera(hasPerspective, turns);
    var side = camera.Direction.Z > 0 ? 1.4f : -1.4f;
    var pillar = camera.Direction.X > 0 ? 0.6f : -0.6f;
    Update(camera, new Vector3(30 + pillar, 0, side));
    Assert.False(_occlusion.IsHiding(2));
  }

  [Fact]
  public void TwoCanVanishAtTheSameTime() {
    var camera = CreateCamera(false, 0);
    // Behind the wall, and close enough to the house that it covers them too.
    Building[] buildings = [Village.CreateWall(0, 0), Village.CreateHouse(Model.Cottage, 3.2f, 3)];
    var occlusion = new Occlusion(buildings);
    camera.Target = new Vector3(-0.8f, 1, -0.8f);
    occlusion.Update(camera, ASPECT, new Vector3(-0.8f, 0, -0.8f), 0.1f);
    Assert.True(occlusion.IsHiding(0) && occlusion.IsHiding(1));
  }

  [Fact]
  public void ReachesTheLeastAndTheWholeOpacity() {
    var camera = CreateCamera(false, 0);
    var away = GetAway(camera);
    Assert.Equal(1, _occlusion.GetOpacity(0));
    var last = 1f;
    for (var frame = 0; frame < 10; frame++) {
      Update(camera, away * 3.6f);
      Assert.InRange(_occlusion.GetOpacity(0), Occlusion.LEAST_OPACITY, last - 0.0001f);
      last = _occlusion.GetOpacity(0);
    }

    for (var frame = 0; frame < 120; frame++) Update(camera, away * 3.6f);

    Assert.Equal(Occlusion.LEAST_OPACITY, _occlusion.GetOpacity(0));
    Assert.Equal(1, _occlusion.GetOpacity(1));
    for (var frame = 0; frame < 120; frame++) Update(camera, away * -3.6f);

    Assert.Equal(1, _occlusion.GetOpacity(0));
  }

  /// <summary>Who shakes at the edge of what hides them does not make it blink.</summary>
  [Fact]
  public void DoesNotBlinkAtTheEdge() {
    var camera = CreateCamera(false, 0);
    var behind = GetAway(camera) * 3.6f;
    var edge = 0f;
    while (Hides(edge)) edge += 0.01f;

    Assert.InRange(edge, 1, 5);
    var changes = 0;
    var isHiding = true;
    var occlusion = new Occlusion(_buildings);
    occlusion.Update(camera, ASPECT, behind, 0.1f);
    for (var frame = 0; frame < 60; frame++) {
      occlusion.Update(camera, ASPECT, behind + camera.Right * (edge + (frame % 2 == 0 ? 0.05f : -0.05f)), 0.1f);
      if (occlusion.IsHiding(0) != isHiding) { changes++; }

      isHiding = occlusion.IsHiding(0);
    }

    Assert.Equal(0, changes);
    // It is free again a little farther than where it was hidden, and not much.
    var free = edge;
    while (occlusion.IsHiding(0) &&
           free < 10) {
      free += 0.01f;
      occlusion.Update(camera, ASPECT, behind + camera.Right * free, 0.1f);
    }

    Assert.InRange(free - edge, 0.1f, 0.7f);

    bool Hides(float side) {
      var fresh = new Occlusion(_buildings);
      fresh.Update(camera, ASPECT, behind + camera.Right * side, 0.1f);
      return fresh.IsHiding(0);
    }
  }

  private static ICamera CreateCamera(bool hasPerspective, int turns) {
    ICamera camera = hasPerspective ? new PerspectiveCamera() : new OrbitCamera();
    camera.Turn(turns);
    camera.Update(10);
    return camera;
  }

  private static Vector3 GetAway(ICamera camera)
    => -Vector3.Normalize(camera.Direction with { Y = 0 });

  private void Update(ICamera camera, Vector3 feet) {
    camera.Target = feet + Vector3.UnitY;
    _occlusion.Update(camera, ASPECT, feet, 1 / 60f);
  }
}
