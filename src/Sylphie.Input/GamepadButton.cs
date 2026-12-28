// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Sylphie.Input;

/// <summary>Buttons of a controller, by their position and not by the name that each brand gives them.</summary>
public enum GamepadButton {
  /// <summary>The bottom button of the right side: A on Xbox and Cross on PlayStation.</summary>
  South,

  /// <summary>The right button of the right side: B on Xbox and Circle on PlayStation.</summary>
  East,

  /// <summary>The left button of the right side: X on Xbox and Square on PlayStation.</summary>
  West,

  /// <summary>The top button of the right side: Y on Xbox and Triangle on PlayStation.</summary>
  North,

  /// <summary>Up on the directional pad.</summary>
  DpadUp,

  /// <summary>Down on the directional pad.</summary>
  DpadDown,

  /// <summary>Left on the directional pad.</summary>
  DpadLeft,

  /// <summary>Right on the directional pad.</summary>
  DpadRight,

  /// <summary>The upper left button of the front.</summary>
  LeftShoulder,

  /// <summary>The upper right button of the front.</summary>
  RightShoulder,

  /// <summary>The left trigger, pressed halfway or more.</summary>
  LeftTrigger,

  /// <summary>The right trigger, pressed halfway or more.</summary>
  RightTrigger,

  /// <summary>A press on the left stick.</summary>
  LeftStick,

  /// <summary>A press on the right stick.</summary>
  RightStick,

  /// <summary>The button that usually pauses.</summary>
  Start,

  /// <summary>The button that usually shows the map, called View, Select or Share.</summary>
  Back,

  /// <summary>The upper left button of the back.</summary>
  LeftPaddle1,

  /// <summary>The lower left button of the back.</summary>
  LeftPaddle2,

  /// <summary>The upper right button of the back.</summary>
  RightPaddle1,

  /// <summary>The lower right button of the back.</summary>
  RightPaddle2
}
