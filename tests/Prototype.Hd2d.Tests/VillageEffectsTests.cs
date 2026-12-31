// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Particles;

namespace Prototype.Hd2d.Tests;

public sealed class VillageEffectsTests {
  private const float ASPECT = 16 / 9f;
  private const float STEP = 1 / 60f;

  private readonly static ImageId _image = new(9);

  private readonly static Building _wall = Village.Buildings.Single(building => building.Model is Model.Wall);

  /// <summary>Where the camera can see the rain from: windows, kinds of camera, and the ends of the zoom.</summary>
  public static TheoryData<float, bool, int> Screens {
    get
    {
      var data = new TheoryData<float, bool, int>();
      foreach (var aspect in new[] { 9 / 16f, 4 / 3f, 16 / 9f, 21 / 9f })
        foreach (var hasPerspective in new[] { false, true })
          foreach (var zoom in new[] { -100, 100 })
            data.Add(aspect, hasPerspective, zoom);

      return data;
    }
  }

  /// <summary>The village does not open with an empty fire.</summary>
  [Fact]
  public void EverythingBurnsFromTheFirstFrame() {
    var effects = new VillageEffects();
    effects.Update(new OrbitCamera(), ASPECT, STEP);
    foreach (var emitter in effects.Smoke) Assert.True(emitter.AliveCount > 2);

    Assert.True(effects.AliveCount > 50);
  }

  /// <summary>
  ///   Where a particle crosses a surface, its edge is a straight line, so the smoke must never touch the wall. Its
  ///   drawing turns to the camera, so its corners can be anywhere around it.
  /// </summary>
  [Fact]
  public void TheSmokeNeverTouchesTheWall() {
    var effects = new VillageEffects { Amount = VillageEffects.MOST };
    var camera = new OrbitCamera();
    var seen = 0;
    for (var frame = 0; frame < 1200; frame++) {
      effects.Update(camera, ASPECT, STEP);
      foreach (var emitter in effects.Smoke)
        foreach (var particle in emitter.Particles) {
          seen++;
          var away = Vector2.Zero;
          var place = _wall.Place;
          away.X = MathF.Max(MathF.Abs(particle.Position.X - place.X) - 1.5f, 0);
          away.Y = MathF.Max(MathF.Abs(particle.Position.Z - place.Z) - 0.2f, 0);
          var above = MathF.Max(particle.Position.Y - 2.6f, 0);
          Assert.True(new Vector3(away, above).Length() > particle.Size.Length() / 2, $"{particle.Position}");
        }
    }

    Assert.True(seen > 1000);
  }

  /// <summary>Every part of the screen has rain, and none has much less than the others.</summary>
  [Theory]
  [MemberData(nameof(Screens))]
  public void TheRainFillsTheScreen(float aspect, bool hasPerspective, int zoom) {
    const int COLUMNS = 6;
    const int ROWS = 6;
    ICamera camera = hasPerspective ? new PerspectiveCamera() : new OrbitCamera();
    camera.Target = new Vector3(3, 1, -4);
    camera.Zoom(zoom);
    camera.Turn(1);
    camera.Update(60);
    var effects = new VillageEffects { IsRaining = true };
    var counts = new int[COLUMNS * ROWS];
    for (var frame = 0; frame < 240; frame++) {
      effects.Update(camera, aspect, STEP * 4);
      foreach (var emitter in effects.Drops)
        foreach (var particle in emitter.Particles)
          if (camera.Project(particle.Position, aspect) is { X: >= 0 and < 1, Y: >= 0 and < 1 } point) {
            counts[(int)(point.Y * ROWS) * COLUMNS + (int)(point.X * COLUMNS)]++;
          }
    }

    var average = counts.Average();
    Assert.True(average / 240 > 1, $"{average / 240} in each part");
    // With perspective, the top of the screen sees farther, so it has more drops, and they are smaller.
    Assert.True(counts.Min() > average * (hasPerspective ? 0.35f : 0.7f),
      $"{counts.Min() / average}: {string.Join(' ', counts)}");
  }

  [Fact]
  public void TheRainFallsToTheGround() {
    var effects = new VillageEffects { IsRaining = true };
    var camera = new OrbitCamera();
    var lowest = float.MaxValue;
    for (var frame = 0; frame < 120; frame++) {
      effects.Update(camera, ASPECT, STEP);
      foreach (var emitter in effects.Drops)
        foreach (var particle in emitter.Particles)
          lowest = MathF.Min(lowest, particle.Position.Y);
    }

    Assert.InRange(lowest, -0.01f, 0.1f);
  }

  /// <summary>When it stops, the drops in the air still fall. When it starts, they come from the sky.</summary>
  [Fact]
  public void TheRainStartsAndStopsWithoutCuttingDrops() {
    var effects = new VillageEffects();
    var camera = new OrbitCamera();
    effects.Update(camera, ASPECT, STEP);
    Assert.Equal(0, CountDrops());
    effects.IsRaining = true;
    effects.Update(camera, ASPECT, STEP);
    Assert.True(CountDrops() > 0);
    foreach (var emitter in effects.Drops)
      foreach (var particle in emitter.Particles)
        Assert.True(particle.Position.Y > Effects.SKY - 1);

    for (var frame = 0; frame < 120; frame++) effects.Update(camera, ASPECT, STEP);

    var raining = CountDrops();
    effects.IsRaining = false;
    effects.Update(camera, ASPECT, STEP);
    Assert.InRange(CountDrops(), raining * 0.9f, raining);
    for (var frame = 0; frame < 60; frame++) effects.Update(camera, ASPECT, STEP);

    Assert.Equal(0, CountDrops());

    int CountDrops() {
      var count = 0;
      foreach (var emitter in effects.Drops) count += emitter.AliveCount;

      return count;
    }
  }

  /// <summary>The new emitters have lived their last seconds, so nothing starts again on the screen.</summary>
  [Theory]
  [InlineData(0)]
  [InlineData(0.5f)]
  [InlineData(2)]
  public void TheAmountChangesEveryEmitter(float amount) {
    var effects = new VillageEffects { IsRaining = true };
    var camera = new OrbitCamera();
    effects.Update(camera, ASPECT, STEP);
    var before = new double[effects.Emitters.Length];
    var after = new double[effects.Emitters.Length];
    Count(before);
    effects.Amount = amount;
    effects.Update(camera, ASPECT, STEP);
    Assert.InRange(effects.AliveCount, before.Sum() / 180 * amount * 0.8, before.Sum() / 180 * amount * 1.2);
    Count(after);
    for (var index = 0; index < before.Length; index++)
      Assert.InRange(after[index], before[index] * amount * 0.7, before[index] * amount * 1.3);

    void Count(double[] sums) {
      for (var frame = 0; frame < 180; frame++) {
        effects.Update(camera, ASPECT, 0.1f);
        for (var index = 0; index < sums.Length; index++) sums[index] += effects.Emitters[index].AliveCount;
      }
    }
  }

  [Fact]
  public void TheSameAmountChangesNothing() {
    var effects = new VillageEffects();
    effects.Update(new OrbitCamera(), ASPECT, STEP);
    var emitter = effects.Emitters[0];
    effects.Amount = 1;
    effects.Update(new OrbitCamera(), ASPECT, STEP);
    Assert.Same(emitter, effects.Emitters[0]);
  }

  /// <summary>Pixels of other sizes would not look like a part of the same drawing.</summary>
  [Fact]
  public void EveryParticleHasThePixelsOfTheVillage() {
    var effects = new VillageEffects { IsRaining = true };
    var camera = new OrbitCamera();
    for (var frame = 0; frame < 60; frame++) effects.Update(camera, ASPECT, STEP);

    var frameOfAll = new RenderFrame();
    effects.Fill(frameOfAll, _image);
    Assert.Equal(effects.AliveCount, frameOfAll.Billboards.Length);
    var sizes = Enum.GetValues<EffectPart>().ToDictionary(Pictures.GetPart, part => Pictures.GetPartPixels(part).Size);
    foreach (var billboard in frameOfAll.Billboards) {
      Assert.Equal(_image, billboard.Image);
      var pixels = sizes[billboard.Source];
      Assert.Equal(0, billboard.Rotation);
      Assert.Equal(pixels.Width / 20f, billboard.Size.X, 0.0001f);
      Assert.Equal(pixels.Height / 20f, billboard.Size.Y, 0.0001f);
    }
  }

  /// <summary>The altar has lights that add up, and they stay around it.</summary>
  [Fact]
  public void TheAltarHasLights() {
    var effects = new VillageEffects();
    for (var frame = 0; frame < 120; frame++) effects.Update(new OrbitCamera(), ASPECT, STEP);

    var altar = Village.Props.Single(prop => prop.Model is Model.Altar).Place;
    var lights = effects.Emitters.ToArray().Where(emitter => emitter.Effect.IsAdditive).ToArray();
    Assert.Equal(4, lights.Length);
    Assert.All(lights, emitter =>
    {
      Assert.True(emitter.AliveCount > 0);
      foreach (var particle in emitter.Particles)
        Assert.InRange(Vector2.Distance(altar, new Vector2(particle.Position.X, particle.Position.Z)), 0, 1.6f);
    });
  }

  [Fact]
  public void NoEffectNeedsMorePlacesThanItHas()
    => Assert.All(CreateAll(), emitter =>
    {
      var effect = emitter.Effect;
      Assert.True(effect.Capacity >= effect.Rate * effect.Lifetime.Maximum, $"{effect.Rate}");
    });

  private static ParticleEmitter[] CreateAll() {
    var effects = new VillageEffects();
    effects.Update(new OrbitCamera(), ASPECT, STEP);
    return effects.Emitters.ToArray();
  }
}
