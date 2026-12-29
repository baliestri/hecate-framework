// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.Particles;

/// <summary>
///   Gives birth to the particles of an effect and moves them. It starts stopped, and nothing happens to it outside
///   <see cref="Update" />.
/// </summary>
/// <remarks>
///   The same seed with the same calls gives the same particles. Dividing the same time in another way only changes how
///   the numbers are rounded, as long as the emitter does not move.
/// </remarks>
public sealed class ParticleEmitter {
  private readonly ParticleBirth[] _births; // The ones alive now, from the oldest to the newest.
  private readonly PriorityQueue<byte, double> _deaths; // When each place is free again, while an update goes on.
  private readonly Particle[] _particles;
  private readonly ulong _seed;
  private int _burst; // Still to be born.
  private long _emitted; // Born one by one since the start.
  private Vector3 _from; // Where the emitter was in the last update.
  private long _limit; // How many are born one by one until the end.
  private ulong _number; // Of the next particle, since the emitter was created or reset.
  private double _start;
  private double _time;

  /// <summary>Creates an emitter, with all the memory that it will use.</summary>
  /// <param name="effect">What the particles are like.</param>
  /// <param name="seed">Where the random numbers start. No emitter changes the ones of another.</param>
  public ParticleEmitter(ParticleEffect effect, ulong seed) {
    ArgumentNullException.ThrowIfNull(effect);
    Effect = effect;
    _seed = seed;
    _births = new ParticleBirth[effect.Capacity];
    _deaths = new PriorityQueue<byte, double>(effect.Capacity);
    _particles = new Particle[effect.Capacity];
  }

  /// <summary>What the particles are like.</summary>
  public ParticleEffect Effect { get; }

  /// <summary>
  ///   Matrix that takes points from the emitter to the world, from the next <see cref="Update" /> on. Particles that stay
  ///   in the world are born along the way between two updates; <see cref="Teleport" /> leaves none on the way.
  /// </summary>
  public Matrix4x4 Place { get; set; } = Matrix4x4.Identity;

  /// <summary>Whether more particles will be born.</summary>
  public bool IsEmitting => _burst > 0 || _emitted < _limit;

  /// <summary>Whether there are particles, or there will be. When it is false, a game can forget the emitter.</summary>
  public bool IsAlive => IsEmitting || AliveCount > 0;

  /// <summary>Number of particles alive.</summary>
  public int AliveCount { get; private set; }

  /// <summary>Most particles alive at the same time.</summary>
  public int Capacity => Effect.Capacity;

  /// <summary>The particles alive at the end of the last <see cref="Update" />, from the oldest to the newest.</summary>
  public ReadOnlySpan<Particle> Particles => _particles.AsSpan(0, AliveCount);

  /// <summary>
  ///   Starts to emit, with the burst and the duration from the beginning. The particles alive and the sequence of random
  ///   numbers go on. It does nothing while the emitter emits.
  /// </summary>
  public void Play() {
    if (IsEmitting) { return; }

    _start = _time;
    _burst = Effect.Burst;
    _emitted = 0;
    _limit = CountBirths(Effect);
    _from = Place.Translation;
  }

  /// <summary>Emits nothing else. The particles alive go on to the end of their lives.</summary>
  public void Stop() {
    _burst = 0;
    _emitted = _limit = 0;
  }

  /// <summary>
  ///   Removes the particles and goes back to when the emitter was created: stopped, and at the start of the sequence of
  ///   random numbers. It stays where it is.
  /// </summary>
  public void Reset() {
    Stop();
    _deaths.Clear();
    AliveCount = 0;
    _number = 0;
    _time = 0;
  }

  /// <summary>Moves the emitter without leaving particles on the way.</summary>
  public void Teleport(in Matrix4x4 place) {
    Place = place;
    _from = place.Translation;
  }

  /// <summary>
  ///   Advances the time. Each particle is born, and leaves its place to another one, at its own moment inside of it.
  /// </summary>
  /// <param name="seconds">
  ///   Time to advance. With zero nothing gets older, but the burst of a new start appears, and so does a new place.
  /// </param>
  /// <exception cref="ArgumentOutOfRangeException">The time is negative or not finite.</exception>
  public void Update(float seconds) {
    var end = _time + Check.NotNegative(seconds);
    RemoveDead(end);
    Emit(end);
    FreePlaces(end);
    _time = end;
    _from = Place.Translation;
    for (var index = 0; index < AliveCount; index++) _particles[index] = GetParticle(_births[index]);
  }

  /// <summary>Returns how many particles are born one by one.</summary>
  private static long CountBirths(ParticleEffect effect) {
    if (effect.Rate == 0) { return 0; }

    // The last one can be born at the very end, which decimals such as 0.7 would miss by very little.
    const double TOLERANCE = 1 + 1e-6;
    return effect.Duration is { } duration
      ? (long)Math.Floor((double)duration * effect.Rate * TOLERANCE)
      : long.MaxValue;
  }

  private void RemoveDead(double end) {
    var kept = 0;
    for (var index = 0; index < AliveCount; index++) {
      if (_births[index].Death <= end) { continue; }

      if (kept != index) { _births[kept] = _births[index]; }

      kept++;
    }

    AliveCount = kept;
  }

  private void Emit(double end) {
    for (; _burst > 0; _burst--) GiveBirth(_start, end);

    for (; _emitted < _limit; _emitted++) {
      // From the start each time, so that small errors do not add up.
      var moment = _start + (_emitted + 1) / (double)Effect.Rate;
      if (moment > end) { return; }

      GiveBirth(moment, end);
    }
  }

  /// <summary>Makes room for whatever is born from a moment on.</summary>
  private void FreePlaces(double moment) {
    while (_deaths.TryPeek(out var _, out var death) &&
           death <= moment) _deaths.Dequeue();
  }

  private void GiveBirth(double moment, double end) {
    var random = new ParticleRandom(_seed, _number++);
    FreePlaces(moment);
    if (_deaths.Count == Capacity) { return; }

    // The order of the numbers never changes, whatever the effect uses.
    var lifetime = Effect.Lifetime.At(random.NextSingle());
    var death = moment + lifetime;
    _deaths.Enqueue(0, death);
    if (death <= end) { return; }

    var birth = new ParticleBirth {
      Moment = moment,
      Death = death,
      Lifetime = lifetime,
      Speed = Effect.Speed.At(random.NextSingle()),
      Size = Effect.Size.At(random.NextSingle()),
      Rotation = Effect.Rotation.At(random.NextSingle()),
      Spin = Effect.Spin.At(random.NextSingle())
    };
    (birth.Origin, birth.Direction) = Effect.Shape.Sample(ref random);
    if (!Effect.IsLocal) {
      var amount = end > _time ? (float)((moment - _time) / (end - _time)) : 1;
      birth.Origin = Vector3.TransformNormal(birth.Origin, Place) + Vector3.Lerp(_from, Place.Translation, amount);
      birth.Direction = Vector3.TransformNormal(birth.Direction, Place);
    }

    _births[AliveCount++] = birth;
  }

  private Particle GetParticle(in ParticleBirth birth) {
    var seconds = (float)(_time - birth.Moment);
    var age = MathF.Min(seconds / birth.Lifetime, 1);
    var position = birth.Origin +
                   birth.Direction * (birth.Speed * birth.Lifetime * Effect.SpeedOverLife.Integrate(age));
    if (Effect.IsLocal) { position = Vector3.Transform(position, Place); }

    var size = birth.Size * Effect.SizeOverLife.Evaluate(age);
    return new Particle(position + Effect.Acceleration * (seconds * seconds / 2),
      new Vector2(size * Effect.Aspect, size),
      birth.Rotation + birth.Spin * birth.Lifetime * Effect.SpinOverLife.Integrate(age),
      new Vector4(Effect.Color.Evaluate(age), Effect.Opacity.Evaluate(age)), Effect.Emission.Evaluate(age));
  }
}
