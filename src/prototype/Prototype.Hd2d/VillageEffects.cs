// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Particles;

namespace Prototype.Hd2d;

/// <summary>The emitters of the fire, of the altar, and of the rain.</summary>
public sealed class VillageEffects {
  /// <summary>Most of the <see cref="Amount" />.</summary>
  public const float MOST = 2;

  /// <summary>Emitters of the rain, which are the last ones: the drops, and what they leave on the ground.</summary>
  private const int RAIN = 4;

  private const int SMOKE = 3;
  private const float WARMUP_STEP = 1 / 30f;

  /// <summary>Center of the splashes, which stand on the ground.</summary>
  private const float GROUND = 0.07f;

  /// <summary>Where the smoke goes, which is away from the wall behind the fire.</summary>
  private readonly static Vector3 _wind = Vector3.Normalize(new Vector3(0.08f, 1, 0.24f));

  private readonly static Matrix4x4 _lean =
    Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(Vector3.UnitY, _wind)), MathF.Acos(_wind.Y));

  private readonly static (ParticleEffect Effect, Matrix4x4 Place)[] _effects = [
    (Effects.SmallSmoke, OverFire(1.25f)), (Effects.MediumSmoke, OverFire(2.2f)), (Effects.LargeSmoke, OverFire(3.1f)),
    (Effects.Embers, OverFire(0.5f)), (Effects.LargeEmbers, OverFire(0.5f)), (Effects.Motes, OverAltar(0.3f)),
    (Effects.Stars, OverAltar(1.9f)), (Effects.Crosses, OverAltar(1.2f)), (Effects.Rays, OverAltar(1.1f)),
    (Effects.Rain, Matrix4x4.Identity), (Effects.LightRain, Matrix4x4.Identity),
    (Effects.HeavyRain, Matrix4x4.Identity), (Effects.Splashes, Matrix4x4.Identity)
  ];

  private readonly ParticleEmitter[] _emitters = new ParticleEmitter[_effects.Length];
  private bool _isStale;

  /// <summary>Creates the emitters.</summary>
  public VillageEffects()
    => CreateEmitters();

  /// <summary>
  ///   How many particles are born, where 1 is what the effects say, and <see cref="MOST" /> is the limit. The effects are
  ///   data that never changes, so another amount creates the emitters again.
  /// </summary>
  public float Amount {
    get;
    set
    {
      if (value.Equals(field)) { return; }

      ArgumentOutOfRangeException.ThrowIfNegative(value);
      ArgumentOutOfRangeException.ThrowIfGreaterThan(value, MOST);
      field = value;
      CreateEmitters();
    }
  } = 1;

  /// <summary>Whether it rains. The drops in the air go on to the ground when it stops.</summary>
  public bool IsRaining { get; set; }

  /// <summary>Particles alive.</summary>
  public int AliveCount {
    get
    {
      var count = 0;
      foreach (var emitter in _emitters) count += emitter.AliveCount;

      return count;
    }
  }

  /// <summary>Every emitter.</summary>
  public ReadOnlySpan<ParticleEmitter> Emitters => _emitters;

  /// <summary>The ones of the smoke.</summary>
  public ReadOnlySpan<ParticleEmitter> Smoke => _emitters.AsSpan(0, SMOKE);

  /// <summary>The ones of the drops in the air.</summary>
  public ReadOnlySpan<ParticleEmitter> Drops => _emitters.AsSpan(_emitters.Length - RAIN, RAIN - 1);

  /// <summary>Advances the particles. New emitters live their last seconds first, so that they do not start empty.</summary>
  /// <param name="camera">Camera that sees the village, which the rain follows.</param>
  /// <param name="aspect">Width of the screen divided by its height.</param>
  /// <param name="seconds">Time since the previous frame.</param>
  public void Update(ICamera camera, float aspect, float seconds) {
    ArgumentNullException.ThrowIfNull(camera);
    PlaceRain(camera, aspect);
    for (var index = 0; index < _emitters.Length; index++) {
      var emitter = _emitters[index];
      if (index < _emitters.Length - RAIN || IsRaining) { emitter.Play(); }
      else { emitter.Stop(); }

      if (!_isStale) { continue; }

      emitter.Teleport(emitter.Place);
      for (var time = 0f; time < emitter.Effect.Lifetime.Maximum; time += WARMUP_STEP) emitter.Update(WARMUP_STEP);
    }

    _isStale = false;
    foreach (var emitter in _emitters) emitter.Update(seconds);
  }

  /// <summary>Adds the particles to a frame.</summary>
  /// <param name="frame">Frame to add them to.</param>
  /// <param name="image">The drawing with every <see cref="EffectPart" />.</param>
  public void Fill(RenderFrame frame, ImageId image) {
    foreach (var emitter in _emitters) ParticleExtractor.Extract(emitter, frame, image);
  }

  private static Matrix4x4 OverFire(float height)
    => _lean * Matrix4x4.CreateTranslation(new Vector3(Village.Fire.X, 0, Village.Fire.Y) + _wind * height);

  private static Matrix4x4 OverAltar(float height)
    => Matrix4x4.CreateTranslation(Village.Altar.X, height, Village.Altar.Y);

  private void CreateEmitters() {
    for (var index = 0; index < _emitters.Length; index++) {
      var (effect, place) = _effects[index];
      _emitters[index] = new ParticleEmitter(effect with {
        Rate = effect.Rate * Amount,
        // One place at least, because an effect needs it.
        Capacity = Math.Max((int)MathF.Ceiling(effect.Capacity * Amount), 1)
      }, (ulong)index + 1) { Place = place };
    }

    _isStale = true;
  }

  /// <summary>
  ///   Puts the rain where the camera sees it. The emitters have a disc of one meter, which grows as the camera sees more,
  ///   so the screen always has the same number of drops.
  /// </summary>
  private void PlaceRain(ICamera camera, float aspect) {
    var up = camera.Direction.Y;
    var ground = camera.Target with { Y = 0 };
    // The top and the bottom of the screen, on the ground, are this far from its center.
    var depth = camera.Height / 2 / up;
    var across = camera.Height / 2 * aspect;
    // What is high appears over what is behind it, so the drops of the screen are closer to the camera than its ground.
    var closer = Effects.SKY / 2 * MathF.Sqrt(1 - up * up) / up;
    var away = Vector3.Normalize(camera.Direction with { Y = 0 });
    // A camera with perspective sees more of what is farther.
    var radius = new Vector2(depth + closer, across).Length() * 1.15f;
    var sky = Matrix4x4.CreateScale(radius, 1, radius) * Matrix4x4.CreateRotationX(MathF.PI) *
              Matrix4x4.CreateTranslation(ground + away * closer + new Vector3(0, Effects.SKY, 0));
    foreach (var emitter in Drops) emitter.Place = sky;

    radius = new Vector2(depth, across).Length();
    _emitters[^1].Place = Matrix4x4.CreateScale(radius, 1, radius) *
                          Matrix4x4.CreateTranslation(ground with { Y = GROUND });
  }
}
