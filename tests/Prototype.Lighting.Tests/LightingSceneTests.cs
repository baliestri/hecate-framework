// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Prototype.Lighting.Tests;

public sealed class LightingSceneTests {
  private readonly static MeshId _bulb = new(3);
  private readonly LightingScene _scene = new([new MeshId(0), new MeshId(1), new MeshId(2), _bulb]);

  [Theory]
  [InlineData(LightPreset.Day, 0)]
  [InlineData(LightPreset.Dusk, 3)]
  [InlineData(LightPreset.Night, RenderFrame.MAXIMUM_LIGHTS)]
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
    var shapes = frame.Meshes.Sum(mesh => frame.GetInstances(mesh).Length) - RenderFrame.MAXIMUM_LIGHTS;
    frame.Clear();
    _scene.Fill(frame, LightPreset.Day, 0);
    Assert.Empty(frame.Lights);
    Assert.Equal(shapes, frame.Meshes.Sum(mesh => frame.GetInstances(mesh).Length));
    Assert.NotEqual(Vector3.Zero, frame.SunColor);
  }

  [Fact]
  public void RefusesAnotherNumberOfMeshes()
    => Assert.Throws<ArgumentException>(() => new LightingScene([new MeshId(0)]));

  private RenderFrame Fill(LightPreset preset, float seconds) {
    var frame = new RenderFrame();
    _scene.Fill(frame, preset, seconds);
    return frame;
  }
}
