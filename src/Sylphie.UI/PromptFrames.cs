// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.UI;

/// <summary>Lines that go around a name, to tell the keys and the kinds of buttons of a controller apart.</summary>
/// <remarks>
///   They are for the backgrounds of the styles of <see cref="InputPrompts" />, and have the color of the text, like the
///   symbols.
/// </remarks>
public static class PromptFrames {
  private const float BORDER = 64;
  private readonly static ImageFile _key = Load("Key");
  private readonly static ImageFile _leftTrigger = Load("LeftTrigger");
  private readonly static ImageFile _paddle = Load("Paddle");
  private readonly static ImageFile _rightTrigger = Load("RightTrigger");
  private readonly static ImageFile _round = Load("Round");
  private readonly static ImageFile _shoulder = Load("Shoulder");

  /// <summary>Every image used, to give to the <see cref="Atlas" />.</summary>
  public static IReadOnlyList<ImageFile> Images { get; } =
    [_key, _round, _shoulder, _leftTrigger, _rightTrigger, _paddle];

  /// <summary>Shape of a key.</summary>
  public static Fill Key { get; } = Fill.Mask(_key, BORDER);

  /// <summary>Returns the shape of a button: round, unless it is a shoulder, a trigger, or a paddle.</summary>
  /// <param name="button">Button of a controller.</param>
  public static Fill GetButton(GamepadButton button)
    => Fill.Mask(button switch {
      GamepadButton.LeftShoulder or GamepadButton.RightShoulder => _shoulder,
      GamepadButton.LeftTrigger => _leftTrigger,
      GamepadButton.RightTrigger => _rightTrigger,
      GamepadButton.LeftPaddle1 or GamepadButton.LeftPaddle2 or GamepadButton.RightPaddle1
        or GamepadButton.RightPaddle2 => _paddle,
      var _ => _round
    }, BORDER);

  private static ImageFile Load(string name)
    => new(Path.Combine("Symbols", $"Frame{name}.png"));
}
