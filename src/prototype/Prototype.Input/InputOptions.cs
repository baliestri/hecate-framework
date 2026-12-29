// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Runtime.InteropServices;
using Sylphie.Input;

namespace Prototype.Input;

/// <summary>What was asked for on the command line.</summary>
/// <param name="Width">Width of the window or of the capture, in pixels.</param>
/// <param name="Height">Height of the window or of the capture, in pixels.</param>
/// <param name="Capture">File to save a frame to instead of opening the window, or null.</param>
/// <param name="Device">Device that a capture pretends to use.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct InputOptions(int Width, int Height, string? Capture, SimulatedDevice Device) {
  /// <summary>What a capture shows.</summary>
  public CaptureView View { get; private init; }

  /// <summary>Page of the screen of symbols.</summary>
  public GalleryPage Page { get; private init; }

  /// <summary>Look of the keys and buttons.</summary>
  public PromptLook Look { get; private init; }

  /// <summary>Symbols of the controller that the player prefers, or null for the ones of the controller.</summary>
  public GamepadFamily? Family { get; private init; }

  /// <summary>Reads the arguments, which are names followed by values.</summary>
  /// <exception cref="FormatException">An option is unknown or its value is not valid.</exception>
  public static InputOptions Parse(ReadOnlySpan<string> arguments) {
    var options = new InputOptions(1600, 900, null, SimulatedDevice.Keyboard);
    for (var index = 0; index < arguments.Length; index += 2) {
      var name = arguments[index];
      if (index + 1 == arguments.Length) { throw Invalid(name, "a known option followed by a value"); }

      var value = arguments[index + 1];
      options = name switch {
        "--size" => ParseSize(options, value),
        "--capture" => options with { Capture = value },
        "--view" => options with { View = ParseView(value) },
        "--page" => options with { Page = ParseName<GalleryPage>(name, value) },
        "--look" => options with { Look = ParseName<PromptLook>(name, value) },
        "--family" => options with { Family = ParseName<GamepadFamily>(name, value) },
        "--device" => options with { Device = ParseDevice(value) },
        var _ => throw Invalid(name, "a known option")
      };
    }

    return options;
  }

  private static InputOptions ParseSize(InputOptions options, string value) {
    var parts = value.Split('x');
    if (parts.Length != 2) { throw Invalid("--size", "WIDTHxHEIGHT"); }

    return options with { Width = ParseNumber("--size", parts[0], 1), Height = ParseNumber("--size", parts[1], 1) };
  }

  private static SimulatedDevice ParseDevice(string value)
    => value switch {
      "keyboard" => SimulatedDevice.Keyboard,
      "gamepad" => SimulatedDevice.Gamepad,
      var _ => throw Invalid("--device", "keyboard or gamepad")
    };

  private static T ParseName<T>(string name, string value) where T : struct, Enum {
    foreach (var known in Enum.GetValues<T>())
      if (string.Equals(known.ToString(), value, StringComparison.OrdinalIgnoreCase)) { return known; }

    throw Invalid(name, string.Join(", ", Enum.GetNames<T>()));
  }

  private static CaptureView ParseView(string value)
    => value switch {
      "piece" => CaptureView.Piece,
      "bindings" => CaptureView.Bindings,
      "symbols" => CaptureView.Symbols,
      var _ => throw Invalid("--view", "piece, bindings, or symbols")
    };

  private static int ParseNumber(string name, string value, int minimum)
    => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= minimum
      ? number
      : throw Invalid(name, $"an integer of at least {minimum}");

  private static FormatException Invalid(string name, string expected)
    => new($"{name}: expected {expected}.");
}
