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

  /// <summary>Notices that stay at the same time.</summary>
  public const int VISIBLE = 5;

  private const int DAMAGE = 15;
  private const int CURE = 25;
  private const int REWARD = 10;

  private readonly Signal<int> _health = new(MAXIMUM);
  private readonly SignalList<Notice> _notices = [];
  private readonly Signal<int> _points = new(0);
  private int _lastNumber;
  private float _seconds;

  /// <summary>From zero to <see cref="MAXIMUM" />.</summary>
  public int Health => _health.Value;

  /// <summary>What the player earned.</summary>
  public int Points => _points.Value;

  /// <summary>What happened in the last seconds, from the oldest to the newest.</summary>
  public IReadOnlyList<Notice> Notices => _notices;

  /// <summary>Place of what moves, from zero at the top left of the field to one at the bottom right.</summary>
  public Vector2 Target => new(0.5f + 0.3f * MathF.Sin(_seconds * 0.7f), 0.5f + 0.15f * MathF.Sin(_seconds * 1.4f));

  /// <summary>Moves the target and removes the notices that ended.</summary>
  public void Update(float seconds) {
    _seconds += seconds;
    while (_notices.Count > 0 &&
           _notices[0].End <= _seconds)
      _notices.RemoveAt(0);
  }

  /// <summary>Takes health.</summary>
  public void Hit()
    => ChangeHealth(-DAMAGE, "Lost");

  /// <summary>Gives health back.</summary>
  public void Heal()
    => ChangeHealth(CURE, "Recovered");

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

    _notices.Add(new Notice(++_lastNumber, text, _seconds + DURATION));
  }
}
