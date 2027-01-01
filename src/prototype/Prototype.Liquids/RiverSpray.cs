// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Particles;

namespace Prototype.Liquids;

/// <summary>Drops and mist where a fall reaches the pool.</summary>
public sealed class RiverSpray {
  private const int COUNT = 7;

  private const float LEAN = 0.4f; // In radians.

  /// <summary>Meters per second of the river that each emitter needs more than the one that starts before it.</summary>
  private const float STEP = 0.13f;

  private readonly static ParticleEffect _effect = new() {
    Capacity = 24,
    Lifetime = new FloatRange(0.5f, 1),
    Rate = 18,
    Shape = EmitterShape.Cone(0.7f, 0.3f),
    Speed = new FloatRange(1.2f, 2.8f),
    Acceleration = new Vector3(0, -3, 0),
    Size = new FloatRange(0.3f, 0.8f),
    SizeOverLife = new Curve((0, 0.4f), (1, 1.3f)),
    Color = new ColorCurve(new Vector3(1.9f, 2, 2)),
    Opacity = new Curve((0, 0), (0.15f, 0.7f), (1, 0)),
    Lighting = ParticleLighting.Ambient
  };

  private readonly ParticleEmitter[] _emitters = new ParticleEmitter[COUNT];

  /// <summary>Puts the emitters along the foot of the fall.</summary>
  public RiverSpray() {
    for (var index = 0; index < COUNT; index++) {
      var side = ((index + 0.5f) / COUNT * 2 - 1) * RiverShapes.FALL_SIDE;
      _emitters[index] = new ParticleEmitter(_effect, (ulong)index + 1);
      // In front of the fall, which hides what is behind it, and away from it.
      _emitters[index].Teleport(Matrix4x4.CreateRotationX(LEAN) *
                                Matrix4x4.CreateTranslation(side, RiverShapes.POOL_LEVEL, RiverShapes.FOOT + 0.25f));
    }
  }

  /// <summary>Advances the time.</summary>
  /// <param name="speed">Meters per second of the river. With less, there is less of it.</param>
  /// <param name="seconds">Time to advance.</param>
  public void Update(float speed, float seconds) {
    for (var index = 0; index < COUNT; index++) {
      // Each one is far from the one before it, so a slow river has them along all of the fall.
      var emitter = _emitters[index * 3 % COUNT];
      if (speed > index * STEP) { emitter.Play(); }
      else { emitter.Stop(); }

      emitter.Update(seconds);
    }
  }

  /// <summary>Adds the particles to a frame.</summary>
  public void Extract(RenderFrame frame, ImageId image) {
    foreach (var emitter in _emitters) ParticleExtractor.Extract(emitter, frame, image);
  }
}
