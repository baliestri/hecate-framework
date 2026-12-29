// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Particles;

namespace Sylphie.Tests.Engine;

public sealed class ParticleExtractorTests {
  private readonly RenderFrame _frame = new();

  [Fact]
  public void CopiesWhatAParticleLooksLike() {
    var image = new ImageId(3);
    ParticleExtractor.Extract(Create(new ParticleEffect {
      Capacity = 5, Burst = 1, Lifetime = new FloatRange(2), Speed = new FloatRange(1), Shape = EmitterShape.Cone(0),
      Size = new FloatRange(2), Aspect = 0.5f, Rotation = new FloatRange(0.25f),
      Color = new ColorCurve(new Vector3(1, 2, 3)), Opacity = new Curve(0.5f), Emission = new Curve(4),
      Lighting = ParticleLighting.Ambient, IsAdditive = true, Source = new RectangleF(0.5f, 0, 0.5f, 1)
    }), _frame, image);
    Assert.Equal([
      new Billboard(new Vector3(0, 1, 0), new Vector2(1, 2), new Vector4(1, 2, 3, 0.5f)) {
        Rotation = 0.25f, Image = image, Source = new RectangleF(0.5f, 0, 0.5f, 1), Emission = 4,
        Lighting = BillboardLighting.Ambient, IsAdditive = true
      }
    ], _frame.Billboards.ToArray());
  }

  [Fact]
  public void AnEffectWithoutDetailsIsAColorAlone() {
    ParticleExtractor.Extract(Create(new ParticleEffect { Capacity = 1, Burst = 1, Lifetime = new FloatRange(2) }),
      _frame);
    Assert.Equal([new Billboard(Vector3.Zero, Vector2.One, Vector4.One)], _frame.Billboards.ToArray());
  }

  [Fact]
  public void AddsToWhatIsInTheFrame() {
    var emitter = Create(new ParticleEffect { Capacity = 9, Burst = 4, Lifetime = new FloatRange(2) });
    ParticleExtractor.Extract(emitter, _frame);
    ParticleExtractor.Extract(emitter, _frame, new ImageId(0));
    Assert.Equal(8, _frame.Billboards.Length);
  }

  [Fact]
  public void TakesNoMemoryAfterTheFirstFrames() {
    var emitter = Create(new ParticleEffect { Capacity = 5000, Burst = 5000, Lifetime = new FloatRange(9) });
    Extract();
    var before = GC.GetAllocatedBytesForCurrentThread();
    Extract();
    Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

    void Extract() {
      _frame.Clear();
      ParticleExtractor.Extract(emitter, _frame);
    }
  }

  private static ParticleEmitter Create(ParticleEffect effect) {
    var emitter = new ParticleEmitter(effect, 1);
    emitter.Play();
    emitter.Update(1);
    return emitter;
  }
}
