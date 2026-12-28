// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Network;

/// <summary>What the server decides about. It knows nothing about connections.</summary>
public sealed class Counter {
  /// <summary>First value.</summary>
  public const int START = 50;

  /// <summary>Largest value. The smallest is zero.</summary>
  public const int MAXIMUM = 100;

  /// <summary>Current value.</summary>
  public int Value { get; private set; } = START;

  /// <summary>Changes the value as far as its limits allow, and returns whether it changed.</summary>
  public bool Add(int amount) {
    var before = Value;
    Value = Math.Clamp(Value + amount, 0, MAXIMUM);
    return Value != before;
  }
}
