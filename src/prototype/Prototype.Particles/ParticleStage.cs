// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.Engine;
using Sylphie.Graphics;
using Sylphie.Particles;

namespace Prototype.Particles;

/// <summary>The emitters of a preset, and the shapes around them.</summary>
/// <remarks>It only writes to a frame, so everything here runs without a window.</remarks>
public sealed class ParticleStage {
  /// <summary>Particles of <see cref="ParticlePreset.Many" /> when no other number is asked for.</summary>
  public const int DEFAULT_COUNT = 10_000;

  /// <summary>Seconds between two bursts of <see cref="ParticlePreset.Sparks" />.</summary>
  public const float SPARK_SECONDS = 1.6f;

  /// <summary>Most seconds of the past that a new rate makes again.</summary>
  public const float WARMUP_LIMIT = 6;

  private const float WARMUP_STEP = 1 / 30f;

  private readonly static Matrix4x4 _fire = At(0, 0.75f, 0);
  private readonly static Matrix4x4 _sky = Matrix4x4.CreateRotationX(MathF.PI) * At(0, 9.5f, 0); // Turned down.
  private readonly MeshId _box;
  private readonly MeshId _circle;
  private readonly int _count;
  private readonly List<ParticleEmitter> _emitters = [];
  private readonly MeshId _stone;
  private float _nextBurst = SPARK_SECONDS;
  private float _time;

  /// <summary>Creates the emitters of a preset, which start at once.</summary>
  /// <param name="meshes">The meshes of <see cref="Shapes.CreateAll" />, in the same order.</param>
  /// <param name="preset">What to show.</param>
  /// <param name="count">Particles of the presets that are there to be measured.</param>
  /// <param name="rate">How many particles are born, where 1 is what the effects say.</param>
  public ParticleStage(IReadOnlyList<MeshId> meshes, ParticlePreset preset, int count = DEFAULT_COUNT, float rate = 1) {
    ArgumentNullException.ThrowIfNull(meshes);
    if (meshes.Count != 3) { throw new ArgumentException("The showcase has three meshes.", nameof(meshes)); }

    (_box, _stone, _circle, Preset, _count) = (meshes[0], meshes[1], meshes[2], preset, count);
    CreateEmitters(rate);
    Move();
    foreach (var emitter in _emitters) emitter.Play();
  }

  /// <summary>What it shows.</summary>
  public ParticlePreset Preset { get; }

  /// <summary>
  ///   Unit vector from the scene to the camera. The parts of the fire that go in front of the others move a little in
  ///   this direction, which only changes their order, because the camera has no perspective.
  /// </summary>
  public Vector3 Viewer { get; set; }

  /// <summary>The emitters, in the order in which they are described.</summary>
  public IReadOnlyList<ParticleEmitter> Emitters => _emitters;

  /// <summary>Whether <see cref="Toggle" /> stopped the emitters.</summary>
  public bool IsStopped { get; private set; }

  /// <summary>
  ///   Seconds of the past that <see cref="ChangeRate" /> makes again, which depend only on the effects. The ones that
  ///   end by themselves start from the beginning, and need none.
  /// </summary>
  public float WarmupSeconds {
    get
    {
      var longest = 0f;
      foreach (var emitter in _emitters)
        if (GoesOn(emitter.Effect)) { longest = MathF.Max(longest, emitter.Effect.Lifetime.Maximum); }

      return MathF.Min(longest, WARMUP_LIMIT);
    }
  }

  /// <summary>Number of particles alive in all of the emitters.</summary>
  public int AliveCount {
    get
    {
      var count = 0;
      foreach (var emitter in _emitters) count += emitter.AliveCount;

      return count;
    }
  }

  /// <summary>Returns the light that suits a preset when no other is asked for.</summary>
  public static SceneLight GetDefaultLight(ParticlePreset preset)
    => preset switch {
      ParticlePreset.Fire or ParticlePreset.Sparks or ParticlePreset.Altar => SceneLight.Night,
      ParticlePreset.Rain => SceneLight.Overcast,
      var _ => SceneLight.Day
    };

  /// <summary>Returns how many meters the camera is zoomed in to see the whole of a preset, and little else.</summary>
  public static float GetDefaultZoom(ParticlePreset preset)
    => preset switch {
      ParticlePreset.Fire or ParticlePreset.Sparks => 6,
      ParticlePreset.Altar => 5,
      ParticlePreset.Space or ParticlePreset.Order => 2,
      var _ => 0
    };

  /// <summary>Stops every emitter, whose particles go on to the end, or starts all of them again.</summary>
  public void Toggle() {
    IsStopped = !IsStopped;
    foreach (var emitter in _emitters)
      if (IsStopped) { emitter.Stop(); }
      else { emitter.Play(); }
  }

  /// <summary>Removes every particle and starts all of the emitters from the beginning.</summary>
  public void Restart() {
    IsStopped = false;
    _nextBurst = _time + SPARK_SECONDS;
    foreach (var emitter in _emitters) {
      emitter.Reset();
      emitter.Teleport(emitter.Place);
      emitter.Play();
    }
  }

  /// <summary>
  ///   Changes how many particles are born. The effects are data that never changes, so this creates other emitters. The
  ///   ones that go on without an end live their last seconds again, up to <see cref="WARMUP_LIMIT" />, so that they do
  ///   not start empty. The particles are not the ones from before.
  /// </summary>
  /// <param name="rate">Where 1 is what the effects say.</param>
  public void ChangeRate(float rate) {
    CreateEmitters(rate);
    _nextBurst = _time + SPARK_SECONDS;
    var (now, steps) = (_time, (int)MathF.Ceiling(WarmupSeconds / WARMUP_STEP));
    _time = now - steps * WARMUP_STEP;
    Move();
    if (!IsStopped) {
      foreach (var emitter in _emitters)
        if (GoesOn(emitter.Effect)) { emitter.Play(); }

      for (var step = steps - 1; step >= 0; step--) {
        _time = now - step * WARMUP_STEP;
        Move();
        foreach (var emitter in _emitters) emitter.Update(WARMUP_STEP);
      }
    }

    _time = now;
    Move();
    if (IsStopped) { return; }

    // It does nothing to the ones that already emit.
    foreach (var emitter in _emitters) emitter.Play();
  }

  /// <summary>Moves what moves, and advances the particles.</summary>
  public void Update(float seconds) {
    _time += seconds;
    Move();
    if (Preset is ParticlePreset.Sparks &&
        _time >= _nextBurst) {
      _nextBurst += SPARK_SECONDS;
      if (!IsStopped) { _emitters[0].Play(); }
    }

    foreach (var emitter in _emitters) emitter.Update(seconds);
  }

  /// <summary>Adds the shapes and the lights to the frame, which the caller clears.</summary>
  public void FillScene(RenderFrame frame, SceneLight light) {
    ArgumentNullException.ThrowIfNull(frame);
    SetLight(frame, light);
    Place(frame, _box, new Vector3(60, 0.2f, 60), new Vector3(0, -0.2f, 0),
      Preset is ParticlePreset.Rain ? 0x5B665Au : 0x7E8A74u);
    switch (Preset) {
      case ParticlePreset.Fire:
        AddCampfire(frame);
        break;
      case ParticlePreset.Sparks:
        Place(frame, _box, new Vector3(1.6f, 0.9f, 1), new Vector3(0, 0, 0), 0x55585F);
        AddLight(frame, new Vector3(0, 1.4f, 0), 0xFFB45A, 14 * Emission(), 6);
        break;
      case ParticlePreset.Rain:
        AddHouse(frame);
        break;
      case ParticlePreset.Altar:
        Place(frame, _box, new Vector3(4, 0.3f, 4), Vector3.Zero, 0x8C8F99);
        Place(frame, _box, new Vector3(3, 0.3f, 3), new Vector3(0, 0.3f, 0), 0x8C8F99);
        Place(frame, _box, new Vector3(0.9f, 0.9f, 0.9f), new Vector3(0, 0.6f, 0), 0xB9B4A8);
        // A little above the ground, so that the two never compete for the same depth.
        Turn(frame, _circle, new Vector3(8.6f, 1, 8.6f), new Vector3(0, 0.02f, 0), _time * 0.12f, 0x3FC8FF);
        AddLight(frame, new Vector3(0, 2.4f, 0), 0x6FB8FF, 9, 7);
        break;
      case ParticlePreset.Space:
        foreach (var emitter in _emitters)
          frame.AddInstance(_stone,
            new MeshInstance(Matrix4x4.CreateScale(0.5f) * emitter.Place, LinearColor.FromRgb(0x3F7FBF)));

        break;
      case ParticlePreset.Order:
        AddRow(frame);
        break;
      case ParticlePreset.Many or ParticlePreset.Churn:
        break;
      default:
        throw new InvalidOperationException($"{Preset} is not a preset.");
    }
  }

  /// <summary>Adds the particles to the frame.</summary>
  /// <param name="frame">Frame to add them to.</param>
  /// <param name="atlas">The image of <see cref="Atlas" />, or null to show only the colors.</param>
  public void FillParticles(RenderFrame frame, ImageId? atlas) {
    foreach (var emitter in _emitters) ParticleExtractor.Extract(emitter, frame, atlas);
  }

  /// <summary>Whether particles are born until the emitter is told to stop.</summary>
  private static bool GoesOn(ParticleEffect effect)
    => effect is { Rate: > 0, Duration: null };

  private static ParticleEffect Scale(ParticleEffect effect, float rate)
    => effect with {
      Burst = (int)MathF.Round(effect.Burst * rate),
      Rate = effect.Rate * rate,
      // One place at least, because an effect needs it.
      Capacity = Math.Max((int)MathF.Ceiling(effect.Capacity * rate), 1)
    };

  private void CreateEmitters(float rate) {
    _emitters.Clear();
    foreach (var (effect, place) in GetEffects(Preset, _count))
      _emitters.Add(new ParticleEmitter(Scale(effect, rate), (ulong)_emitters.Count + 1) { Place = place });
  }

  private static (ParticleEffect Effect, Matrix4x4 Place)[] GetEffects(ParticlePreset preset, int count)
    => preset switch {
      ParticlePreset.Fire => [
        (Effects.OuterFlames, _fire), (Effects.InnerFlames, _fire), (Effects.Core, _fire),
        (Effects.Embers, At(0, 0.6f, 0)), (Effects.DenseSmoke, At(0, 2.1f, 0)), (Effects.ThinSmoke, At(0, 2.3f, 0))
      ],
      ParticlePreset.Sparks => [(Effects.Sparks, At(0, 0.95f, 0))],
      ParticlePreset.Rain => [
        (Effects.Rain, _sky), (Effects.LightRain, _sky), (Effects.HeavyRain, _sky),
        (Effects.Splashes, At(0, 0.02f, 0))
      ],
      ParticlePreset.Altar =>
        [(Effects.Motes, At(0, 0.6f, 0)), (Effects.Signs, At(0, 1.6f, 0)), (Effects.Rays, At(0, 0.9f, 0))],
      ParticlePreset.Space => [
        (Effects.Trail with { IsLocal = true }, Matrix4x4.Identity), (Effects.Trail, Matrix4x4.Identity)
      ],
      ParticlePreset.Order => [
        (Effects.Cloud, At(-3, 1, -1.5f)), (Effects.Cloud, At(-3, 1, 1.5f)), (Effects.Cloud, At(-3, 1, 4.5f)),
        (Glow(0xFF8A2B), At(3, 1, -1.5f)), (Glow(0x4DE1FF), At(3, 1, 1.5f)), (Glow(0x9A5CFF), At(3, 1, 4.5f))
      ],
      ParticlePreset.Many => [(Effects.CreateMany(count), At(0, 2, 0))],
      ParticlePreset.Churn => [(Effects.CreateChurn(count), At(0, 2, 0))],
      var _ => throw new ArgumentOutOfRangeException(nameof(preset), preset, "Not a preset.")
    };

  private static ParticleEffect Glow(uint rgb) {
    var color = LinearColor.FromRgb(rgb);
    return Effects.Cloud with { IsAdditive = true, Color = new ColorCurve(new Vector3(color.X, color.Y, color.Z)) };
  }

  private static Matrix4x4 At(float x, float y, float z)
    => Matrix4x4.CreateTranslation(x, y, z);

  /// <summary>Takes the emitters of <see cref="ParticlePreset.Space" /> around, and turns the signs of the altar.</summary>
  private void Move() {
    if (Preset is ParticlePreset.Fire) {
      _emitters[1].Place = _fire * Matrix4x4.CreateTranslation(Viewer * 0.35f);
      _emitters[2].Place = At(0, 0.45f, 0) * Matrix4x4.CreateTranslation(Viewer * 0.6f);
    }

    if (Preset is ParticlePreset.Altar) {
      _emitters[1].Place = Matrix4x4.CreateRotationY(_time * 0.7f) * At(0, 1.6f, 0);
    }

    if (Preset is not ParticlePreset.Space) { return; }

    for (var index = 0; index < 2; index++) {
      var (sine, cosine) = MathF.SinCos(_time * 1.4f);
      // They lean to the outside, so the particles show which way each emitter was turned when they were born.
      _emitters[index].Place = Matrix4x4.CreateRotationZ(-0.9f) * Matrix4x4.CreateRotationY(-_time * 1.4f) *
                               At((index * 2 - 1) * 3.2f + cosine * 1.8f, 1, sine * 1.8f + (1 - index * 2) * 3.2f);
    }
  }

  /// <summary>How strong the light of the sparks is, which follows how many there are.</summary>
  private float Emission()
    => MathF.Min(AliveCount / 100f, 1);

  private void AddCampfire(RenderFrame frame) {
    for (var index = 0; index < 9; index++) {
      var (sine, cosine) = MathF.SinCos(MathF.Tau * index / 9);
      Turn(frame, _stone, new Vector3(0.45f, 0.35f, 0.5f), new Vector3(cosine * 0.85f, 0.12f, sine * 0.85f), index,
        0x8C8F99);
    }

    // Logs that lean on each other in the middle.
    for (var index = 0; index < 6; index++) {
      var lean = Matrix4x4.CreateScale(0.17f, 0.85f, 0.17f) * Matrix4x4.CreateRotationZ(1.05f);
      frame.AddInstance(_box,
        new MeshInstance(
          lean * Matrix4x4.CreateTranslation(0.78f, 0.06f, 0) *
          Matrix4x4.CreateRotationY(MathF.Tau * index / 6 + 0.3f), LinearColor.FromRgb(0x6A452C)));
    }

    Place(frame, _box, new Vector3(0.6f, 0.45f, 2.6f), new Vector3(-3, 0, 0), 0x7A5236);
    Place(frame, _box, new Vector3(2.6f, 0.45f, 0.6f), new Vector3(0, 0, -3), 0x7A5236);
    Place(frame, _box, new Vector3(0.25f, 2.4f, 0.25f), new Vector3(1.5f, 0, 0.6f), 0x7A5236);
    var flicker = 1 + 0.1f * MathF.Sin(_time * 11) + 0.07f * MathF.Sin(_time * 27 + 1);
    AddLight(frame, new Vector3(0, 1.1f, 0), 0xFF9A40, 12 * flicker, 8);
  }

  private void AddHouse(RenderFrame frame) {
    Place(frame, _box, new Vector3(5, 3, 4), new Vector3(-1, 0, -1), 0xC8B89A);
    Place(frame, _box, new Vector3(5.8f, 0.35f, 4.8f), new Vector3(-1, 3, -1), 0x9C4A35);
    Place(frame, _box, new Vector3(4, 0.35f, 3), new Vector3(-1, 3.35f, -1), 0x9C4A35);
    Place(frame, _box, new Vector3(0.1f, 1.8f, 1), new Vector3(1.5f, 0, -1), 0x5A3A26);
    Place(frame, _box, new Vector3(1.3f, 0.9f, 0.1f), new Vector3(-1.6f, 1.2f, 1), 0xFFD98A);
    Place(frame, _box, new Vector3(0.18f, 0.28f, 0.18f), new Vector3(1.65f, 2, -1), 0xFFE2A8);
    // Lamps in front of the window and over the door.
    AddLight(frame, new Vector3(-1.6f, 1.6f, 1.7f), 0xFFB45A, 1.6f, 3.5f);
    AddLight(frame, new Vector3(2.1f, 1.9f, -1), 0xFFB45A, 2.6f, 4.5f);
    Place(frame, _stone, new Vector3(1.4f, 1, 1.2f), new Vector3(3.5f, 0.2f, 3), 0x8C8F99);
  }

  /// <summary>Two rows from the back to the front: something opaque, a cloud, and then glass and clouds in turns.</summary>
  private void AddRow(RenderFrame frame) {
    foreach (var x in new[] { -3f, 3 }) {
      Place(frame, _box, new Vector3(1.2f, 2.4f, 0.4f), new Vector3(x, 0, -3), 0xE6E1D6);
      Place(frame, _box, new Vector3(2.4f, 1.6f, 0.1f), new Vector3(x, 0, 0), 0x3F7FBF, 0.5f);
      Place(frame, _box, new Vector3(2.4f, 1.6f, 0.1f), new Vector3(x, 0, 3), 0xC2543B, 0.5f);
      Place(frame, _box, new Vector3(0.4f, 1.8f, 0.4f), new Vector3(x + 0.6f, 0, 5.6f), 0xD9A441);
    }
  }

  private static void SetLight(RenderFrame frame, SceneLight light) {
    frame.SunDirection = Vector3.Normalize(new Vector3(0.45f, 0.8f, 0.2f));
    (frame.SunColor, frame.AmbientSky, frame.AmbientGround) = light switch {
      SceneLight.Day => (new Vector3(1.6f, 1.25f, 0.9f), new Vector3(0.42f, 0.44f, 0.58f),
        new Vector3(0.3f, 0.21f, 0.16f)),
      SceneLight.Overcast => (new Vector3(0.12f, 0.13f, 0.15f), new Vector3(0.36f, 0.41f, 0.5f),
        new Vector3(0.17f, 0.19f, 0.23f)),
      SceneLight.Night => (Vector3.Zero, new Vector3(0.05f, 0.06f, 0.12f), new Vector3(0.03f, 0.03f, 0.04f)),
      var _ => throw new ArgumentOutOfRangeException(nameof(light), light, "Not a light.")
    };
  }

  private static void AddLight(RenderFrame frame, Vector3 position, uint rgb, float strength, float radius) {
    var color = LinearColor.FromRgb(rgb);
    frame.AddLight(new PointLight(position, radius, new Vector3(color.X, color.Y, color.Z) * strength));
  }

  private static void Place(RenderFrame frame, MeshId mesh, Vector3 size, Vector3 position, uint rgb, float opacity = 1)
    => frame.AddInstance(mesh,
      new MeshInstance(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(position),
        LinearColor.FromRgb(rgb) with { W = opacity }));

  private static void Turn(RenderFrame frame, MeshId mesh, Vector3 size, Vector3 position, float angle, uint rgb)
    => frame.AddInstance(mesh,
      new MeshInstance(
        Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(angle) * Matrix4x4.CreateTranslation(position),
        LinearColor.FromRgb(rgb)));
}
