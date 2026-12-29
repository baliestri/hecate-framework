// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;

namespace Sylphie.UI.Elements;

/// <summary>Control whose value goes from one limit to another, in steps.</summary>
internal abstract class ValueElement(
  StepRange range,
  Action? onCommit,
  ValueNavigation navigation,
  params IEnumerable<Element> parts) : PartsElement(parts) {
  internal override bool IsControl => true;

  /// <summary>What happens when the player finishes a change, or null.</summary>
  internal Action? OnCommit => onCommit;

  internal ValueNavigation Navigation => navigation;

  private protected StepRange Range => range;

  /// <summary>Value on the screen, which is never outside the limits.</summary>
  private protected double Value { get; private set; } = double.NaN;

  /// <summary>Goes to the next step, and returns whether the value changed.</summary>
  internal bool Step(int direction) {
    // The game may have changed it after the last frame.
    Show(Read());
    return Change(range.GetNext(Value, direction));
  }

  /// <summary>The pointer went down at a point of the window. Returns whether the value changed.</summary>
  internal abstract bool Press(Vector2 point);

  /// <summary>The pointer is still down, even if it left. Returns whether the value changed.</summary>
  internal abstract bool Follow(Vector2 point, float seconds);

  /// <summary>Returns the value that the game has.</summary>
  private protected abstract double Read();

  /// <summary>Gives a value to the game.</summary>
  private protected abstract void Write(double value);

  /// <summary>Returns the value in the precision of the game.</summary>
  private protected virtual double Round(double value)
    => value;

  /// <summary>Places the parts for another value.</summary>
  private protected abstract void ApplyValue();

  private protected void Show(double value) {
    Value = Round(range.Limit(value));
    ApplyValue();
  }

  /// <summary>Gives another value to the game, and returns whether what is on the screen changed.</summary>
  private protected bool Change(double value) {
    var before = Value;
    value = Round(value);
    if (value.Equals(before)) { return false; }

    // The game may keep something else.
    Write(value);
    Show(Read());
    return !Value.Equals(before);
  }
}
