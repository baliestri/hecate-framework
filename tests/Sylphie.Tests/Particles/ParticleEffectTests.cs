// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Particles;

namespace Sylphie.Tests.Particles;

public sealed class ParticleEffectTests {
  private readonly static ParticleEffect _effect = new() { Capacity = 1, Lifetime = new FloatRange(1) };

  public static TheoryData<float> NotFinite => [float.NaN, float.PositiveInfinity, float.NegativeInfinity];

  [Theory]
  [MemberData(nameof(NotFinite))]
  public void RefusesWhatIsNotFinite(float value) {
    Refuses(() => _effect with { Rate = value });
    Refuses(() => _effect with { Duration = value });
    Refuses(() => _effect with { Aspect = value });
    Refuses(() => _effect with { Acceleration = new Vector3(0, 0, value) });
    Refuses(() => new FloatRange(value));
    Refuses(() => new FloatRange(0, value));
    Refuses(() => new FloatRange(value, 0));
    Refuses(() => EmitterShape.Cone(value));
    Refuses(() => EmitterShape.Cone(0, value));
  }

  [Fact]
  public void RefusesWhatIsOutOfItsLimits() {
    Refuses(() => _effect with { Capacity = 0 });
    Refuses(() => _effect with { Burst = -1 });
    Refuses(() => _effect with { Rate = -1 });
    Refuses(() => _effect with { Duration = -1 });
    Refuses(() => _effect with { Lifetime = new FloatRange(0, 1) });
    Refuses(() => _effect with { Lifetime = default });
    Refuses(() => _effect with { Size = new FloatRange(-1, 1) });
    Refuses(() => _effect with { Aspect = 0 });
    Refuses(() => new FloatRange(2, 1));
    Refuses(() => EmitterShape.Cone(-0.1f));
    Refuses(() => EmitterShape.Cone(3.2f));
    Refuses(() => EmitterShape.Cone(0, -1));
  }

  [Fact]
  public void AcceptsTheLimits() {
    var effect = _effect with {
      Burst = 0, Rate = 0, Duration = 0, Size = new FloatRange(0), Shape = EmitterShape.Cone(MathF.PI),
      Speed = new FloatRange(-1, 1)
    };
    Assert.Equal((0, 0f, 0f), (effect.Burst, effect.Rate, effect.Duration));
  }

  private static void Refuses(Func<object> create)
    => Assert.Throws<ArgumentOutOfRangeException>(create);
}
