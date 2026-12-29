// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Particles;

namespace Sylphie.Tests.Particles;

public sealed class ParticleEmitterTests {
  private readonly static ParticleEffect _up = new() {
    Capacity = 100, Lifetime = new FloatRange(10), Speed = new FloatRange(1), Shape = EmitterShape.Cone(0)
  };

  private readonly static ParticleEffect _varied = new() {
    Capacity = 500, Burst = 20, Rate = 90, Lifetime = new FloatRange(0.3f, 1.4f), Speed = new FloatRange(1, 3),
    SpeedOverLife = new Curve((0, 1), (0.4f, 0.7f), (1, 0)), Acceleration = new Vector3(0, -9.8f, 1),
    Size = new FloatRange(0.1f, 0.4f), SizeOverLife = new Curve((0, 0.2f), (1, 1)),
    Rotation = new FloatRange(-1, 1), Spin = new FloatRange(-2, 2), SpinOverLife = new Curve((0, 1), (1, 0.5f)),
    Opacity = new Curve((0, 0), (0.1f, 1), (1, 0)), Emission = new Curve((0, 4), (1, 0)),
    Color = new ColorCurve((0, Vector3.One), (1, Vector3.UnitX)), Shape = EmitterShape.Cone(0.4f, 0.3f)
  };

  [Fact]
  public void BirthsAreSpreadOverTheTimeOfAnUpdate() {
    var emitter = Play(_up with { Rate = 4 });
    emitter.Update(1);
    // Born at 0.25, 0.5, 0.75, and 1, each one went up for the rest of the second.
    Assert.Equal([0.75f, 0.5f, 0.25f, 0], Heights(emitter));
  }

  [Theory]
  [InlineData(1)]
  [InlineData(2)]
  [InlineData(10)]
  [InlineData(60)]
  [InlineData(144)]
  [InlineData(977)]
  public void TheDivisionOfTheTimeDoesNotMatter(int updates) {
    // Not at the exact moment of a birth.
    const float SECONDS = 2.0049f;
    var (once, many) = (Play(_varied), Play(_varied));
    once.Update(SECONDS);
    for (var index = 0; index < updates; index++) many.Update(SECONDS / updates);

    AssertClose(once.Particles, many.Particles);
    Assert.InRange(once.AliveCount, 50, 130);
  }

  [Fact]
  public void TheDivisionOfTheTimeDoesNotMatterWhenItIsFull() {
    const float SECONDS = 3.0049f;
    var full = _varied with { Capacity = 30 };
    var (once, many) = (Play(full), Play(full));
    once.Update(SECONDS);
    foreach (var part in new[] { 0.7f, 0.0001f, 0.3f, 1.1f, 0.9048f }) many.Update(part);

    AssertClose(once.Particles, many.Particles);
    Assert.InRange(once.AliveCount, 25, 30);
  }

  [Fact]
  public void TheSameCallsGiveTheSameParticles() {
    var (first, second) = (Play(_varied), Play(_varied));
    for (var index = 0; index < 300; index++) {
      var seconds = 0.001f * (index % 30);
      first.Update(seconds);
      second.Update(seconds);
      Assert.Equal(first.Particles.ToArray(), second.Particles.ToArray());
    }
  }

  [Fact]
  public void AnotherSeedGivesOtherParticles() {
    var (first, second) = (Play(_varied), Play(_varied, 2));
    first.Update(1);
    second.Update(1);
    Assert.NotEqual(first.Particles[0], second.Particles[0]);
  }

  [Fact]
  public void EmittersDoNotChangeEachOther() {
    var (alone, together, other) = (Play(_varied), Play(_varied), Play(_varied, 9));
    for (var index = 0; index < 50; index++) {
      alone.Update(0.02f);
      together.Update(0.02f);
      other.Update(0.013f);
    }

    Assert.Equal(alone.Particles.ToArray(), together.Particles.ToArray());
  }

  /// <summary>One dies at 0.3 s, so the one that is born at 0.5 s has a place, even in the same update.</summary>
  [Theory]
  [InlineData(1)]
  [InlineData(7)]
  public void ADeathLeavesAPlaceInTheSameUpdate(int updates) {
    var emitter = Play(_up with { Capacity = 1, Lifetime = new FloatRange(0.3f), Burst = 1, Rate = 2 });
    for (var index = 0; index < updates; index++) emitter.Update(0.6f / updates);

    Assert.Equal(0.1f, Assert.Single(Heights(emitter)), 4);
  }

  [Fact]
  public void ADeathComesBeforeABirthAtTheSameMoment() {
    var emitter = Play(_up with { Capacity = 1, Lifetime = new FloatRange(0.5f), Rate = 2 });
    emitter.Update(1);
    Assert.Equal([0f], Heights(emitter));
  }

  [Fact]
  public void WhenFullTheNewOnesAreNotBorn() {
    var emitter = Play(_up with { Capacity = 3, Burst = 5, Rate = 1 });
    emitter.Update(2);
    Assert.Equal([2f, 2, 2], Heights(emitter));
    Assert.Equal((3, 3), (emitter.AliveCount, emitter.Capacity));
  }

  /// <summary>Each particle has its own numbers, whether or not the ones before it had a place.</summary>
  [Fact]
  public void WhatDidNotFitDoesNotChangeTheNextOnes() {
    var varied = _up with { Size = new FloatRange(0, 1), Lifetime = new FloatRange(0.45f), Rate = 10 };
    var (all, few) = (Play(varied), Play(varied with { Capacity = 2 }));
    all.Update(1.95f);
    few.Update(1.95f);
    var sizes = all.Particles.ToArray().Select(particle => particle.Size.Y).ToArray();
    Assert.InRange(few.AliveCount, 1, 2);
    Assert.True(all.AliveCount > few.AliveCount);
    Assert.All(few.Particles.ToArray(), particle => Assert.Contains(particle.Size.Y, sizes));
  }

  [Fact]
  public void WhatIsBornAndDiesInTheSameUpdateIsNotSeen() {
    var emitter = Play(_up with { Lifetime = new FloatRange(0.1f), Rate = 10, Duration = 0.5f });
    emitter.Update(5);
    Assert.Equal(0, emitter.AliveCount);
    Assert.False(emitter.IsAlive);
  }

  [Fact]
  public void MovesByTheAreaUnderTheSpeed() {
    var emitter = Play(_up with {
      Burst = 1, Lifetime = new FloatRange(2), Speed = new FloatRange(3), SpeedOverLife = new Curve((0, 1), (1, 0))
    });
    emitter.Update(1);
    // Half of the life: 3 m/s that fell to 1.5 m/s, during one second.
    Assert.Equal(2.25f, Heights(emitter)[0], 4);
    emitter.Update(0.999f);
    Assert.Equal(3, Heights(emitter)[0], 3);
  }

  [Fact]
  public void TurnsByTheAreaUnderTheSpin() {
    var emitter = Play(_up with {
      Burst = 1, Lifetime = new FloatRange(2), Rotation = new FloatRange(0.5f), Spin = new FloatRange(4),
      SpinOverLife = new Curve((0, 1), (1, 0))
    });
    emitter.Update(1);
    Assert.Equal(0.5f + 3, emitter.Particles[0].Rotation, 4);
  }

  [Fact]
  public void LooksChangeWithTheAge() {
    var emitter = Play(_up with {
      Burst = 1, Lifetime = new FloatRange(4), Size = new FloatRange(2), SizeOverLife = new Curve((0, 1), (1, 3)),
      Aspect = 0.5f, Color = new ColorCurve((0, Vector3.Zero), (0.5f, new Vector3(1, 2, 4))),
      Opacity = new Curve((0, 1), (1, 0)), Emission = new Curve((0, 8), (1, 0))
    });
    emitter.Update(1);
    var particle = emitter.Particles[0];
    Assert.Equal(new Vector2(1.5f, 3), particle.Size);
    Assert.Equal(new Vector4(0.5f, 1, 2, 0.75f), particle.Color);
    Assert.Equal(6, particle.Emission);
  }

  [Theory]
  [InlineData(true)]
  [InlineData(false)]
  public void AccelerationIsOfTheWorldEvenWhenTheEmitterIsTurned(bool isLocal) {
    var emitter = Play(_up with {
        Burst = 1, IsLocal = isLocal, Acceleration = new Vector3(0, -2, 0)
      }, place: Matrix4x4.CreateScale(3) * Matrix4x4.CreateRotationZ(-MathF.PI / 2) *
                Matrix4x4.CreateTranslation(10, 0, 0));
    emitter.Update(2);
    // It goes along the X axis, three times faster because of the scale, and falls as if there was none.
    AssertNear(new Vector3(16, -4, 0), emitter.Particles[0].Position);
    Assert.Equal(new Vector2(1), emitter.Particles[0].Size);
  }

  [Fact]
  public void LocalOnesFollowTheEmitter() {
    var emitter = Play(_up with { Burst = 1, IsLocal = true });
    emitter.Update(1);
    emitter.Place = Matrix4x4.CreateRotationZ(-MathF.PI / 2) * Matrix4x4.CreateTranslation(0, 5, 0);
    emitter.Update(1);
    AssertNear(new Vector3(2, 5, 0), emitter.Particles[0].Position);
  }

  [Fact]
  public void WorldOnesStayAndOnlyTheNewOnesTurn() {
    var emitter = Play(_up with { Burst = 1, Rate = 1 });
    emitter.Update(0.5f);
    emitter.Teleport(Matrix4x4.CreateRotationZ(-MathF.PI / 2) * Matrix4x4.CreateTranslation(0, 0, 7));
    emitter.Update(1.0f);
    AssertNear(new Vector3(0, 1.5f, 0), emitter.Particles[0].Position);
    AssertNear(new Vector3(0.5f, 0, 7), emitter.Particles[1].Position);
  }

  [Fact]
  public void WorldOnesAreBornAlongTheWayOfTheEmitter() {
    var emitter = Play(_up with { Rate = 4, Speed = default });
    emitter.Place = Matrix4x4.CreateTranslation(8, 0, 0);
    emitter.Update(1);
    Assert.Equal([2f, 4, 6, 8], emitter.Particles.ToArray().Select(particle => particle.Position.X));
    emitter.Place = Matrix4x4.CreateTranslation(8, 0, 4);
    emitter.Update(0.5f);
    Assert.Equal([2f, 4], emitter.Particles.ToArray().Skip(4).Select(particle => particle.Position.Z));
  }

  [Fact]
  public void ATeleportLeavesNoTrail() {
    var emitter = Play(_up with { Rate = 4, Speed = default });
    emitter.Update(1);
    emitter.Teleport(Matrix4x4.CreateTranslation(100, 0, 0));
    emitter.Update(1);
    Assert.Equal([0f, 0, 0, 0, 100, 100, 100, 100],
      emitter.Particles.ToArray().Select(particle => particle.Position.X));
  }

  [Fact]
  public void PlayingAfterAMoveLeavesNoTrail() {
    var emitter = new ParticleEmitter(_up with { Rate = 4, Speed = default }, 1);
    emitter.Update(1);
    emitter.Place = Matrix4x4.CreateTranslation(100, 0, 0);
    emitter.Play();
    emitter.Update(1);
    Assert.All(emitter.Particles.ToArray(), particle => Assert.Equal(100, particle.Position.X));
  }

  [Fact]
  public void StartsStopped() {
    var emitter = new ParticleEmitter(_varied, 1);
    emitter.Update(1);
    Assert.Equal((false, false, 0), (emitter.IsEmitting, emitter.IsAlive, emitter.AliveCount));
  }

  [Fact]
  public void StoppingLetsTheOnesAliveFinish() {
    var emitter = Play(_up with { Rate = 10, Lifetime = new FloatRange(1) });
    emitter.Update(0.55f);
    emitter.Stop();
    Assert.Equal((false, true, 5), (emitter.IsEmitting, emitter.IsAlive, emitter.AliveCount));
    emitter.Update(0.6f);
    Assert.Equal((true, 4), (emitter.IsAlive, emitter.AliveCount));
    emitter.Update(0.5f);
    Assert.Equal((false, 0), (emitter.IsAlive, emitter.AliveCount));
  }

  [Fact]
  public void PlayingAgainStartsAnotherBurstAndGoesOnWithTheSequence() {
    var emitter = Play(_up with { Burst = 2, Size = new FloatRange(0, 1) });
    emitter.Update(1);
    emitter.Play();
    emitter.Update(1);
    Assert.Equal([2f, 2, 1, 1], Heights(emitter));
    Assert.Equal(4, emitter.Particles.ToArray().DistinctBy(particle => particle.Size.Y).Count());
  }

  [Fact]
  public void PlayingWhileItEmitsDoesNothing() {
    var emitter = Play(_up with { Burst = 2, Rate = 1 });
    emitter.Update(0.5f);
    emitter.Play();
    emitter.Update(0.6f);
    Assert.Equal(3, emitter.AliveCount);
  }

  [Fact]
  public void ResettingGoesBackToTheStart() {
    var (used, fresh) = (Play(_varied), Play(_varied));
    used.Update(1.23f);
    used.Reset();
    Assert.Equal((false, false, 0, 0),
      (used.IsEmitting, used.IsAlive, used.AliveCount, used.Particles.Length));
    used.Play();
    used.Update(0.7f);
    fresh.Update(0.7f);
    Assert.Equal(fresh.Particles.ToArray(), used.Particles.ToArray());
  }

  [Fact]
  public void ABurstWithoutARateEndsAtOnce() {
    var emitter = Play(_up with { Burst = 10 });
    Assert.Equal((true, true, 0), (emitter.IsEmitting, emitter.IsAlive, emitter.AliveCount));
    emitter.Update(0);
    Assert.Equal((false, true, 10), (emitter.IsEmitting, emitter.IsAlive, emitter.AliveCount));
  }

  [Fact]
  public void NothingToEmitIsNotPlaying() {
    Assert.False(Play(_up).IsAlive);
    Assert.False(Play(_up with { Duration = 0, Rate = 5 }).IsAlive);
  }

  [Fact]
  public void ADurationOfZeroHasOnlyTheBurst() {
    var emitter = Play(_up with { Burst = 3, Rate = 100, Duration = 0 });
    emitter.Update(1);
    Assert.Equal((false, 3), (emitter.IsEmitting, emitter.AliveCount));
  }

  [Theory]
  [InlineData(4, 1, 4)]
  [InlineData(10, 0.7f, 7)]
  [InlineData(10, 0.3f, 3)]
  [InlineData(30, 1.1f, 33)]
  [InlineData(4, 0.6f, 2)]
  public void ABirthAtTheEndOfTheDurationHappens(float rate, float duration, int expected) {
    var emitter = Play(_up with { Rate = rate, Duration = duration });
    emitter.Update(duration * 0.99f);
    Assert.True(emitter.IsAlive);
    emitter.Update(5);
    Assert.Equal((false, expected), (emitter.IsEmitting, emitter.AliveCount));
  }

  [Fact]
  public void AnUpdateOfZeroChangesNothingTwice() {
    var emitter = Play(_varied);
    emitter.Update(0.5f);
    var before = emitter.Particles.ToArray();
    emitter.Update(0);
    emitter.Update(0);
    Assert.Equal(before, emitter.Particles.ToArray());
  }

  [Fact]
  public void KeepsTheTimeAfterManyHours() {
    var emitter = Play(_up with { Lifetime = new FloatRange(1), Rate = 100 });
    emitter.Update(10 * 3600);
    emitter.Update(1 / 128f);
    var heights = Heights(emitter);
    Assert.Equal(100, heights.Length);
    for (var index = 1; index < heights.Length; index++) Assert.Equal(0.01f, heights[index - 1] - heights[index], 5);
  }

  [Theory]
  [InlineData(-0.1f)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void RefusesATimeThatMakesNoSense(float seconds)
    => Assert.Throws<ArgumentOutOfRangeException>(() => Play(_up).Update(seconds));

  [Fact]
  public void TakesNoMemoryAfterItIsCreated() {
    // Always full, with particles that die and are born in every update.
    var emitter = Play(_varied with { Capacity = 2000, Rate = 5000 });
    for (var index = 0; index < 100; index++) emitter.Update(0.016f);

    // Each round ends emitting again, so that the next one also has particles that die and are born.
    Assert.Equal(0, Garbage.Measure(() =>
    {
      for (var index = 0; index < 40; index++) emitter.Update(0.016f);

      emitter.Stop();
      emitter.Play();
      emitter.Update(1);
      emitter.Reset();
      emitter.Play();
    }));
  }

  private static ParticleEmitter Play(ParticleEffect effect, ulong seed = 1, Matrix4x4? place = null) {
    var emitter = new ParticleEmitter(effect, seed) { Place = place ?? Matrix4x4.Identity };
    emitter.Play();
    return emitter;
  }

  private static float[] Heights(ParticleEmitter emitter)
    => [.. emitter.Particles.ToArray().Select(particle => MathF.Round(particle.Position.Y, 5))];

  private static void AssertNear(Vector3 expected, Vector3 actual)
    => Assert.True(Vector3.Distance(expected, actual) < 0.001f, $"{expected} is not {actual}.");

  private static void AssertClose(ReadOnlySpan<Particle> expected, ReadOnlySpan<Particle> actual) {
    Assert.Equal(expected.Length, actual.Length);
    for (var index = 0; index < expected.Length; index++) {
      var (first, second) = (expected[index], actual[index]);
      AssertNear(first.Position, second.Position);
      Assert.True(Vector2.Distance(first.Size, second.Size) < 0.001f);
      Assert.True(Vector4.Distance(first.Color, second.Color) < 0.001f);
      Assert.Equal(first.Rotation, second.Rotation, 0.001f);
      Assert.Equal(first.Emission, second.Emission, 0.001f);
    }
  }
}
