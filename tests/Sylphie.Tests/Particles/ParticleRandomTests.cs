// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Particles;

namespace Sylphie.Tests.Particles;

public sealed class ParticleRandomTests {
  /// <summary>The values that the authors of SplitMix64 publish for this seed.</summary>
  [Fact]
  public void FollowsSplitMix64() {
    var random = new ParticleRandom(1234567);
    ulong[] expected = [
      6457827717110365317, 3203168211198807973, 9817491932198370423, 4593380528125082431, 16408922859458223821
    ];
    foreach (var value in expected) Assert.Equal(value, random.Next());
  }

  [Fact]
  public void DependsOnTheSeedAndOnTheNumber() {
    var seen = new HashSet<ulong>();
    for (var seed = 0ul; seed < 100; seed++)
      for (var number = 0ul; number < 100; number++)
        Assert.True(seen.Add(new ParticleRandom(seed, number).Next()));

    Assert.Equal(new ParticleRandom(5, 7).Next(), new ParticleRandom(5, 7).Next());
  }

  [Fact]
  public void SpreadsBetweenZeroAndOne() {
    const int COUNT = 100_000;
    var counts = new int[10];
    for (var number = 0ul; number < COUNT; number++) {
      var random = new ParticleRandom(1, number);
      var value = random.NextSingle();
      Assert.InRange(value, 0, 0.99999997f);
      counts[(int)(value * 10)]++;
    }

    Assert.All(counts, count => Assert.InRange(count, COUNT * 0.095, COUNT * 0.105));
  }

  [Fact]
  public void APointGoesToEverySide() {
    var sum = Vector3.Zero;
    var up = 0;
    for (var number = 0ul; number < 10_000; number++) {
      var random = new ParticleRandom(1, number);
      var (origin, direction) = EmitterShape.Point.Sample(ref random);
      Assert.Equal(Vector3.Zero, origin);
      Assert.Equal(1, direction.Length(), 4);
      sum += direction;
      if (direction.Y > 0.5f) { up++; }
    }

    Assert.True(sum.Length() / 10_000 < 0.03f);
    // A quarter of the surface of a sphere is above half of its radius.
    Assert.InRange(up, 2300, 2700);
  }

  [Fact]
  public void AConeOpensUpToItsAngleFromItsDisc() {
    var (farthest, widest) = (0f, 0f);
    for (var number = 0ul; number < 10_000; number++) {
      var random = new ParticleRandom(2, number);
      var (origin, direction) = EmitterShape.Cone(0.5f, 2).Sample(ref random);
      Assert.Equal(0, origin.Y);
      Assert.Equal(1, direction.Length(), 4);
      farthest = MathF.Max(farthest, origin.Length());
      widest = MathF.Max(widest, MathF.Acos(MathF.Min(direction.Y, 1)));
    }

    Assert.InRange(farthest, 1.98f, 2.0001f);
    Assert.InRange(widest, 0.49f, 0.501f);
  }

  [Fact]
  public void AConeWithoutAngleIsParallel() {
    var random = new ParticleRandom(3, 0);
    Assert.Equal(Vector3.UnitY, EmitterShape.Cone(0, 5).Sample(ref random).Direction);
  }

  [Fact]
  public void EveryShapeTakesTheSameNumbers() {
    var (first, second) = (new ParticleRandom(4, 0), new ParticleRandom(4, 0));
    EmitterShape.Point.Sample(ref first);
    EmitterShape.Cone(0.3f, 1).Sample(ref second);
    Assert.Equal(first.Next(), second.Next());
    Assert.NotEqual(new ParticleRandom(4, 0).Next(), first.Next());
  }
}
