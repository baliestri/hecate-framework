// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;
using Sylphie.Particles;

namespace Prototype.Particles.Tests;

public sealed class ParticleStageTests {
  private const float STEP = 1 / 60f;
  private readonly static MeshId[] _meshes = [new(0), new(1), new(2)];

  public static TheoryData<ParticlePreset> Presets => [.. Enum.GetValues<ParticlePreset>()];

  [Theory]
  [MemberData(nameof(Presets))]
  public void EveryEmitterShowsParticles(ParticlePreset preset) {
    var stage = Create(preset, 1);
    Assert.All(stage.Emitters, emitter => Assert.True(emitter.AliveCount > 0));
    var frame = Fill(stage, SceneLight.Day);
    Assert.Equal(stage.AliveCount, frame.Billboards.Length);
    Assert.NotEmpty(frame.Meshes);
  }

  [Theory]
  [MemberData(nameof(Presets))]
  public void IsTheSameEveryTime(ParticlePreset preset)
    => Assert.Equal(Fill(Create(preset, 2), SceneLight.Day).Billboards.ToArray(),
      Fill(Create(preset, 2), SceneLight.Day).Billboards.ToArray());

  [Theory]
  [InlineData(ParticlePreset.Fire)]
  [InlineData(ParticlePreset.Rain)]
  [InlineData(ParticlePreset.Altar)]
  [InlineData(ParticlePreset.Space)]
  public void HasPlacesForEveryParticle(ParticlePreset preset) {
    // A full emitter gives birth to no one, which would leave holes in the effect.
    var stage = Create(preset, 0);
    for (var step = 0; step < 600; step++) {
      stage.Update(STEP);
      Assert.All(stage.Emitters, emitter => Assert.True(emitter.AliveCount < emitter.Capacity));
    }
  }

  [Fact]
  public void AnEffectThatGoesOnFitsInItsCapacity()
    => Assert.All([
        Effects.OuterFlames, Effects.InnerFlames, Effects.Core, Effects.Embers, Effects.DenseSmoke, Effects.ThinSmoke,
        Effects.Rays, Effects.Rain, Effects.LightRain, Effects.HeavyRain, Effects.Splashes, Effects.Motes,
        Effects.Signs,
        Effects.Trail
      ],
      effect => Assert.True(effect.Capacity >= effect.Rate * effect.Lifetime.Maximum));

  [Fact]
  public void SparksComeInBursts() {
    var stage = Create(ParticlePreset.Sparks, 0);
    var emitter = Assert.Single(stage.Emitters);
    stage.Update(STEP);
    Assert.True(emitter.AliveCount >= emitter.Effect.Burst);
    Advance(stage, ParticleStage.SPARK_SECONDS - 0.1f);
    Assert.False(emitter.IsAlive);
    Advance(stage, 0.15f);
    Assert.True(emitter.AliveCount >= emitter.Effect.Burst);
  }

  [Fact]
  public void AStoppedStageRunsOutOfParticles() {
    var stage = Create(ParticlePreset.Sparks, 0.1f);
    stage.Toggle();
    Assert.True(stage.AliveCount > 0);
    Advance(stage, 5);
    Assert.Equal(0, stage.AliveCount);
    stage.Toggle();
    Advance(stage, 0.1f);
    Assert.True(stage.AliveCount > 0);
  }

  [Fact]
  public void RainFalls() {
    // Nothing dies in this time, so each drop is still at the same index.
    var stage = Create(ParticlePreset.Rain, 0.5f);
    var before = stage.Emitters[0].Particles.ToArray();
    Advance(stage, 0.1f);
    Assert.All(before.Zip(stage.Emitters[0].Particles.ToArray()), drop =>
    {
      Assert.InRange(drop.First.Position.Y - drop.Second.Position.Y, 1.14f, 1.36f);
      Assert.Equal(drop.First.Position.X, drop.Second.Position.X, 3);
      Assert.Equal(drop.First.Position.Z, drop.Second.Position.Z, 3);
    });
  }

  [Theory]
  [InlineData(1)]
  [InlineData(-1)]
  public void TheHottestFlamesAreInFrontFromEverySide(float side) {
    var stage = new ParticleStage(_meshes, ParticlePreset.Fire)
      { Viewer = new Vector3(side * 0.6f, 0.5f, side * 0.6f) };
    Advance(stage, 1);
    var (outer, inner, core) = (GetDepth(0), GetDepth(1), GetDepth(2));
    Assert.True(outer < inner && inner < core, $"{outer} {inner} {core}");

    float GetDepth(int emitter) {
      return Vector3.Dot(stage.Emitters[emitter].Place.Translation with { Y = 0 }, stage.Viewer);
    }
  }

  [Fact]
  public void TheCircleIsAboveTheGround() {
    var frame = Fill(Create(ParticlePreset.Altar, 1), SceneLight.Night);
    var circle = Assert.Single(frame.GetInstances(_meshes[2]).ToArray());
    var ground = frame.GetInstances(_meshes[0])[0].World;
    Assert.InRange(circle.World.Translation.Y - Vector3.Transform(Vector3.UnitY, ground).Y, 0.01f, 0.05f);
  }

  [Fact]
  public void OnlyOneOfTheMovingEmittersTakesItsParticlesAlong() {
    var stage = Create(ParticlePreset.Space, 3);
    Assert.True(GetSpread(stage.Emitters[0]) < 2);
    Assert.True(GetSpread(stage.Emitters[1]) > 3);

    static float GetSpread(ParticleEmitter emitter) {
      var spread = 0f;
      foreach (var particle in emitter.Particles)
        spread = MathF.Max(spread, Vector3.Distance(particle.Position, emitter.Place.Translation));

      return spread;
    }
  }

  [Fact]
  public void ManyStaysTheSameAndChurnDoesNot() {
    var many = new ParticleStage(_meshes, ParticlePreset.Many, 300);
    var churn = new ParticleStage(_meshes, ParticlePreset.Churn, 300);
    Advance(many, 5);
    Advance(churn, 5);
    Assert.Equal(300, many.AliveCount);
    Assert.False(many.Emitters[0].IsEmitting);
    Assert.InRange(churn.AliveCount, 285, 300);
    Assert.True(churn.Emitters[0].IsEmitting);
  }

  [Theory]
  [MemberData(nameof(Presets))]
  public void NightHasNoSun(ParticlePreset preset) {
    var stage = Create(preset, 1);
    var day = Fill(stage, SceneLight.Day);
    var night = Fill(stage, SceneLight.Night);
    Assert.Equal(Vector3.Zero, night.SunColor);
    Assert.True(night.AmbientSky.Length() < day.AmbientSky.Length() / 2);
  }

  [Fact]
  public void OvercastIsBetweenDayAndNightAndAlmostHasNoShadow() {
    var stage = Create(ParticlePreset.Rain, 1);
    var (day, overcast, night) = (Fill(stage, SceneLight.Day), Fill(stage, SceneLight.Overcast),
      Fill(stage, SceneLight.Night));
    Assert.InRange(overcast.AmbientSky.Length(), night.AmbientSky.Length() * 2, day.AmbientSky.Length());
    Assert.InRange(overcast.SunColor.Length(), 0.01f, overcast.AmbientSky.Length() / 2);
    Assert.True(overcast.AmbientSky.Z > overcast.AmbientSky.X); // Cold.
    Assert.Equal(SceneLight.Overcast, ParticleStage.GetDefaultLight(ParticlePreset.Rain));
  }

  [Fact]
  public void TheGroundIsDarkerInTheRain() {
    Assert.True(GetGround(ParticlePreset.Rain).Length() < GetGround(ParticlePreset.Fire).Length() * 0.75f);

    static Vector3 GetGround(ParticlePreset preset) {
      var tint = Fill(Create(preset, 0), SceneLight.Day).GetInstances(_meshes[0])[0].Tint;
      return new Vector3(tint.X, tint.Y, tint.Z);
    }
  }

  [Fact]
  public void RefusesAnotherNumberOfMeshes()
    => Assert.Throws<ArgumentException>(() => new ParticleStage([new MeshId(0)], ParticlePreset.Fire));

  private static ParticleStage Create(ParticlePreset preset, float seconds) {
    var stage = new ParticleStage(_meshes, preset, 200);
    Advance(stage, seconds);
    return stage;
  }

  private static void Advance(ParticleStage stage, float seconds) {
    for (var step = 0; step < (int)MathF.Round(seconds / STEP); step++) stage.Update(STEP);
  }

  private static RenderFrame Fill(ParticleStage stage, SceneLight light) {
    var frame = new RenderFrame();
    stage.FillScene(frame, light);
    stage.FillParticles(frame, new ImageId(0));
    return frame;
  }
}
