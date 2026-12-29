// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Runtime.InteropServices;
using Sylphie.Input;

namespace Prototype.Interface;

/// <summary>What was asked for on the command line.</summary>
/// <param name="Width">Width of the window or of the capture, in pixels.</param>
/// <param name="Height">Height of the window or of the capture, in pixels.</param>
/// <param name="Capture">File to save a frame to instead of opening the window, or null.</param>
/// <param name="Page">First page.</param>
/// <param name="Device">Device that a capture pretends to use.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct InterfaceOptions(int Width, int Height, string? Capture, Page Page, InputDevice Device) {
  /// <summary>Reads the arguments, which are names followed by values.</summary>
  /// <exception cref="FormatException">An option is unknown or its value is not valid.</exception>
  public static InterfaceOptions Parse(ReadOnlySpan<string> arguments) {
    var options = new InterfaceOptions(1600, 900, null, Page.Buttons, InputDevice.KeyboardAndMouse);
    for (var index = 0; index < arguments.Length; index += 2) {
      var name = arguments[index];
      if (index + 1 == arguments.Length) { throw Invalid(name, "a known option followed by a value"); }

      var value = arguments[index + 1];
      options = name switch {
        "--size" => ParseSize(options, value),
        "--capture" => options with { Capture = value },
        "--page" => options with { Page = ParsePage(value) },
        "--device" => options with { Device = ParseDevice(value) },
        var _ => throw Invalid(name, "a known option")
      };
    }

    return options;
  }

  private static InterfaceOptions ParseSize(InterfaceOptions options, string value) {
    var parts = value.Split('x');
    if (parts.Length != 2) { throw Invalid("--size", "WIDTHxHEIGHT"); }

    return options with { Width = ParseNumber("--size", parts[0], 1), Height = ParseNumber("--size", parts[1], 1) };
  }

  private static Page ParsePage(string value) {
    foreach (var page in Enum.GetValues<Page>())
      if (string.Equals(page.ToString(), value, StringComparison.OrdinalIgnoreCase)) { return page; }

    throw Invalid("--page", string.Join(", ", Enum.GetNames<Page>()));
  }

  private static InputDevice ParseDevice(string value)
    => value switch {
      "keyboard" => InputDevice.KeyboardAndMouse,
      "gamepad" => InputDevice.Gamepad,
      var _ => throw Invalid("--device", "keyboard or gamepad")
    };

  private static int ParseNumber(string name, string value, int minimum)
    => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= minimum
      ? number
      : throw Invalid(name, $"an integer of at least {minimum}");

  private static FormatException Invalid(string name, string expected)
    => new($"{name}: expected {expected}.");
}
