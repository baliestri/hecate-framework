// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>Parts of a controller that are pressed or tilted little by little.</summary>
public enum GamepadAxis {
  /// <summary>The left stick, from -1 at the left to 1 at the right.</summary>
  LeftX,

  /// <summary>The left stick, from -1 at the bottom to 1 at the top.</summary>
  LeftY,

  /// <summary>The right stick, from -1 at the left to 1 at the right.</summary>
  RightX,

  /// <summary>The right stick, from -1 at the bottom to 1 at the top.</summary>
  RightY,

  /// <summary>The left trigger, from 0 to 1.</summary>
  LeftTrigger,

  /// <summary>The right trigger, from 0 to 1.</summary>
  RightTrigger
}
