// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Lighting.Tests;

public sealed class LightingSceneTests {
  private readonly static MeshId _bulb = new(3);
  private readonly LightingScene _scene = new([new MeshId(0), new MeshId(1), new MeshId(2), _bulb, new MeshId(4)]);

  [Theory]
  [InlineData(LightPreset.Day, 0)]
  [InlineData(LightPreset.Dusk, 3)]
  [InlineData(LightPreset.Night, 8)]
  [InlineData(LightPreset.Wide, 0)]
  [InlineData(LightPreset.Lamps, LightingScene.DEFAULT_LAMPS)]
  public void EachPresetHasItsLamps(LightPreset preset, int lamps) {
    var frame = Fill(preset, 12.5f);
    Assert.Equal(lamps, frame.Lights.Count);
    Assert.Equal(frame.Lights.Select(light => light.Position),
      frame.GetInstances(_bulb).ToArray().Select(bulb => bulb.World.Translation));
  }

  [Theory]
  [InlineData(0)]
  [InlineData(17.3f)]
  [InlineData(1000)]
  public void TheSunOfTheDayStaysAboveTheGround(float seconds) {
    var sun = Fill(LightPreset.Day, seconds).SunDirection;
    Assert.Equal(1, sun.Length(), 5);
    Assert.Equal(MathF.Sin(50 * MathF.PI / 180), sun.Y, 5);
  }

  [Fact]
  public void TheSunOfTheDayGoesAroundOnce() {
    var start = Fill(LightPreset.Day, 0).SunDirection;
    Assert.True(Vector3.Distance(start, Fill(LightPreset.Day, LightingScene.DAY_SECONDS / 2).SunDirection) > 1);
    Assert.True(Vector3.Distance(start, Fill(LightPreset.Day, LightingScene.DAY_SECONDS).SunDirection) < 1e-4f);
  }

  [Fact]
  public void TheNightHasNoSun()
    => Assert.Equal(Vector3.Zero, Fill(LightPreset.Night, 3).SunColor);

  [Fact]
  public void TheLampsOfTheNightMove()
    => Assert.NotEqual(Fill(LightPreset.Night, 0).Lights[0].Position, Fill(LightPreset.Night, 1).Lights[0].Position);

  [Theory]
  [InlineData(LightPreset.Day)]
  [InlineData(LightPreset.Dusk)]
  [InlineData(LightPreset.Night)]
  [InlineData(LightPreset.Wide)]
  [InlineData(LightPreset.Lamps)]
  [InlineData(LightPreset.Fade)]
  public void TheSameMomentGivesTheSameFrame(LightPreset preset) {
    var (first, second) = (Fill(preset, 4.25f), Fill(preset, 4.25f));
    Assert.Equal(first.SunDirection, second.SunDirection);
    Assert.Equal(first.Lights, second.Lights);
    Assert.Equal(first.Meshes, second.Meshes);
    foreach (var mesh in first.Meshes)
      Assert.Equal(first.GetInstances(mesh).ToArray(), second.GetInstances(mesh).ToArray());
  }

  [Fact]
  public void AFrameChangesPresetAfterBeingCleared() {
    var frame = Fill(LightPreset.Night, 0);
    var shapes = frame.Meshes.Sum(mesh => frame.GetInstances(mesh).Length) - frame.Lights.Count;
    frame.Clear();
    _scene.Fill(frame, LightPreset.Day, 0);
    Assert.Empty(frame.Lights);
    Assert.Equal(shapes, frame.Meshes.Sum(mesh => frame.GetInstances(mesh).Length));
    Assert.NotEqual(Vector3.Zero, frame.SunColor);
  }

  [Fact]
  public void TheShapesVanishAndComeBack() {
    Assert.Equal(1, GetOpacities(0).Min(), 5);
    Assert.Equal(0, GetOpacities(LightingScene.FADE_SECONDS / 2).Min(), 5);
    Assert.Equal(1, GetOpacities(LightingScene.FADE_SECONDS).Min(), 5);
    Assert.All(Enumerable.Range(0, 100).SelectMany(step => GetOpacities(step * 0.1f)),
      opacity => Assert.InRange(opacity, 0, 1));
  }

  [Fact]
  public void SomethingStaysBehindAndInFrontOfWhatVanishes() {
    var opacities = GetOpacities(LightingScene.FADE_SECONDS / 2);
    Assert.Equal(2, opacities.Distinct().Count());
    Assert.True(opacities.Count(opacity => opacity >= 1) > 3); // More than the ground and the walls.
  }

  [Fact]
  public void AFixedOpacityDoesNotFollowTheTime() {
    var scene = new LightingScene([new MeshId(0), new MeshId(1), new MeshId(2), _bulb, new MeshId(4)])
      { Opacity = 0.3f };
    foreach (var seconds in new[] { 0, 1.7f, 4 }) {
      var frame = new RenderFrame();
      scene.Fill(frame, LightPreset.Fade, seconds);
      Assert.Equal([0.3f, 1], GetOpacities(frame).Distinct().Order());
    }
  }

  [Theory]
  [InlineData(LightPreset.Day)]
  [InlineData(LightPreset.Dusk)]
  [InlineData(LightPreset.Night)]
  [InlineData(LightPreset.Wide)]
  [InlineData(LightPreset.Lamps)]
  public void OnlyOnePresetIsTransparent(LightPreset preset)
    => Assert.All(GetOpacities(Fill(preset, 4)), opacity => Assert.Equal(1, opacity));

  [Fact]
  public void TheWideGroundIsFullOfColumns() {
    var frame = Fill(LightPreset.Wide, 0);
    var ground = frame.GetInstances(new MeshId(0)).ToArray().Max(box => box.World.M11);
    Assert.Equal(LightingScene.WIDE_SIDE, ground);
    var places = frame.GetInstances(new MeshId(1)).ToArray().Select(column => column.World.Translation).ToArray();
    foreach (var corner in new[] { new(-1, 0, -1), new(1, 0, -1), new(-1, 0, 1), new(1, 0, 1), Vector3.Zero })
      Assert.Contains(places, place => Vector3.Distance(place, corner * ground / 2) < 8);

    Assert.All(places, place => Assert.InRange(MathF.Max(MathF.Abs(place.X), MathF.Abs(place.Z)), 0, ground / 2));
  }

  [Theory]
  [InlineData(1)]
  [InlineData(64)]
  [InlineData(100)]
  [InlineData(RenderFrame.MAXIMUM_LIGHTS)]
  public void TheLampsAreAllOverTheWideGround(int count) {
    var scene = new LightingScene([new MeshId(0), new MeshId(1), new MeshId(2), _bulb, new MeshId(4)])
      { LampCount = count };
    var frame = new RenderFrame();
    scene.Fill(frame, LightPreset.Lamps, 3.5f);
    Assert.Equal(count, frame.Lights.Count);
    Assert.Equal(Vector3.Zero, frame.SunColor);
    Assert.All(frame.Lights, light => Assert.InRange(
      MathF.Max(MathF.Abs(light.Position.X), MathF.Abs(light.Position.Z)), 0, LightingScene.WIDE_SIDE / 2));
    var nearest = frame.Lights.Select(light => frame.Lights.Where(other => other != light)
      .Select(other => Vector3.Distance(light.Position, other.Position)).DefaultIfEmpty(float.MaxValue).Min()).Min();
    Assert.True(nearest > LightingScene.WIDE_SIDE / MathF.Ceiling(MathF.Sqrt(count)) / 2);
  }

  [Fact]
  public void TheCameraMovesOverTheScreen() {
    var camera = new OrbitCamera { Target = new Vector3(3, 1, -2) };
    camera.Turn(1);
    camera.Update(0.1f);
    var place = camera.Project(LightingScene.Move(camera.Target, camera.Right, new Vector2(2, 3)), 1);
    Assert.Equal(0.5f + 2 / camera.Height, place.X, 4);
    Assert.Equal(0.5f - 3 * 0.5f / camera.Height, place.Y, 4); // The camera sees the ground at 30°.
  }

  [Fact]
  public void TheCameraStopsAtTheEndOfTheGround() {
    var target = LightingScene.Move(new Vector3(0, 1, 0), Vector3.UnitX, new Vector2(500, -500));
    Assert.Equal(new Vector3(LightingScene.WIDE_SIDE / 2, 1, LightingScene.WIDE_SIDE / 2), target);
  }

  [Fact]
  public void RefusesAnotherNumberOfMeshes()
    => Assert.Throws<ArgumentException>(() => new LightingScene([new MeshId(0)]));

  private float[] GetOpacities(float seconds)
    => GetOpacities(Fill(LightPreset.Fade, seconds));

  private static float[] GetOpacities(RenderFrame frame)
    => [
      .. frame.Meshes.SelectMany(mesh => frame.GetInstances(mesh).ToArray()).Select(instance => instance.Tint.W)
    ];

  private RenderFrame Fill(LightPreset preset, float seconds) {
    var frame = new RenderFrame();
    _scene.Fill(frame, preset, seconds);
    return frame;
  }
}
