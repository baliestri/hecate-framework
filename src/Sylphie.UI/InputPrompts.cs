// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Input;

namespace Sylphie.UI;

/// <summary>How the screens of a <see cref="ScreenStack" /> show the commands of the player.</summary>
/// <param name="getLabel">
///   Returns the name of a key or a button in a family of controllers, such as <c>SdlWindow.GetLabel</c>.
/// </param>
public sealed class InputPrompts(Func<ButtonBinding, GamepadFamily, string> getLabel) {
  private readonly Func<ButtonBinding, GamepadFamily, string> _getLabel =
    getLabel ?? throw new ArgumentNullException(nameof(getLabel));

  /// <summary>
  ///   Drawings in the place of names. What is already on the screen follows another set, whose images must all be in the
  ///   <see cref="Atlas" />.
  /// </summary>
  public PromptSymbols Symbols {
    get;
    set
    {
      ArgumentNullException.ThrowIfNull(value);
      field = value;
    }
  } = PromptSymbols.Default;

  /// <summary>Look of a key, and of what belongs to the mouse. It is never narrower than tall.</summary>
  /// <remarks>A symbol has the same space at the sides as above it, because the wider one is for names.</remarks>
  public Style Key { get; init; } = Style.Empty;

  /// <summary>Look of a button or a stick of a controller. It is never narrower than tall.</summary>
  /// <inheritdoc cref="Key" path="/remarks" />
  public Style Button { get; init; } = Style.Empty;

  /// <summary>
  ///   Gives a look of its own to some buttons, such as the triggers. The ones without it have <see cref="Button" />.
  /// </summary>
  public Func<GamepadButton, Style?> GetButtonStyle { get; init; } = _ => null;

  /// <summary>Space between the parts, in pixels of a screen that is 1080 pixels tall.</summary>
  public float Spacing {
    get;
    init
    {
      ArgumentOutOfRangeException.ThrowIfNegative(value);
      field = value;
    }
  } = 4;

  /// <summary>Names one modifier at a time. Without it, they are Ctrl, Shift, and Alt.</summary>
  public Func<Modifiers, string> GetModifierLabel { get; init; } =
    modifier => modifier == Modifiers.Control ? "Ctrl" : modifier.ToString();

  internal Style GetStyle(ButtonBinding button)
    => button.GamepadButton is { } gamepad ? GetButtonStyle(gamepad) ?? Button : Key;

  internal string GetLabel(ButtonBinding button, GamepadFamily family)
    => _getLabel(button, family);
}
