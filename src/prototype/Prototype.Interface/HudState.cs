// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;

namespace Prototype.Interface;

/// <summary>State of a pretended game. It knows nothing about who shows it.</summary>
public sealed class HudState {
  /// <summary>Full health.</summary>
  public const int MAXIMUM = 100;

  /// <summary>Health that deserves a warning, or less.</summary>
  public const int LOW = 30;

  /// <summary>Seconds that a notice stays.</summary>
  public const float DURATION = 3;

  /// <summary>Seconds until the player can recover health again.</summary>
  public const float COOLDOWN = 4;

  /// <summary>Notices that stay at the same time.</summary>
  public const int VISIBLE = 5;

  private const int DAMAGE = 15;
  private const int CURE = 20;
  private const int REWARD = 10;

  private readonly Signal<float> _cooldown = new(0);
  private readonly Signal<int> _health = new(MAXIMUM);
  private readonly SignalList<Notice> _notices = [];
  private readonly Signal<int> _points = new(0);
  private int _lastNumber;

  /// <summary>From zero to <see cref="MAXIMUM" />.</summary>
  public int Health => _health.Value;

  /// <summary>Whether there is health to take.</summary>
  public bool CanHit => Health > 0;

  /// <summary>Whether there is health to give back, and the time for it arrived.</summary>
  public bool CanHeal => Health < MAXIMUM && Cooldown <= 0;

  /// <summary>How much is left until the player can recover health again, from 1 to 0.</summary>
  public float Cooldown => _cooldown.Value;

  /// <summary>Seconds since the game started.</summary>
  public float Seconds { get; private set; }

  /// <summary>What the player earned.</summary>
  public int Points => _points.Value;

  /// <summary>What happened in the last seconds, from the oldest to the newest.</summary>
  public IReadOnlyList<Notice> Notices => _notices;

  /// <summary>Place of what moves, from zero at the top left of the field to one at the bottom right.</summary>
  public Vector2 Target => new(0.5f + 0.3f * MathF.Sin(Seconds * 0.7f), 0.5f + 0.15f * MathF.Sin(Seconds * 1.4f));

  /// <summary>Moves the target, brings the next recovery closer, and removes the notices that ended.</summary>
  public void Update(float seconds) {
    Seconds += seconds;
    _cooldown.Value = MathF.Max(_cooldown.Value - seconds / COOLDOWN, 0);
    while (_notices.Count > 0 &&
           _notices[0].End <= Seconds)
      _notices.RemoveAt(0);
  }

  /// <summary>Takes health.</summary>
  public void Hit()
    => ChangeHealth(-DAMAGE, "Lost");

  /// <summary>Gives health back, when it can.</summary>
  public void Heal() {
    if (!CanHeal) { return; }

    ChangeHealth(CURE, "Recovered");
    _cooldown.Value = 1;
  }

  /// <summary>Gives points.</summary>
  public void Score() {
    _points.Value += REWARD;
    Notify($"Scored {REWARD}");
  }

  private void ChangeHealth(int amount, string verb) {
    var before = _health.Value;
    _health.Value = Math.Clamp(before + amount, 0, MAXIMUM);
    if (_health.Value != before) { Notify($"{verb} {Math.Abs(_health.Value - before)}"); }
  }

  private void Notify(string text) {
    if (_notices.Count == VISIBLE) { _notices.RemoveAt(0); }

    _notices.Add(new Notice(++_lastNumber, text, Seconds + DURATION));
  }
}
