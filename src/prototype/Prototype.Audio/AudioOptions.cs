// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Runtime.InteropServices;

namespace Prototype.Audio;

/// <summary>What was asked for on the command line.</summary>
/// <param name="Width">Width of the window or of the capture, in pixels.</param>
/// <param name="Height">Height of the window or of the capture, in pixels.</param>
/// <param name="Capture">File to save a frame or a recording to instead of opening the window, or null.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct AudioOptions(int Width, int Height, string? Capture) {
  /// <summary>Whether the capture is of the sound, and not of the window.</summary>
  public bool IsRecording => HasExtension(Capture, ".wav");

  /// <summary>Reads the arguments, which are names followed by values.</summary>
  /// <exception cref="FormatException">An option is unknown or its value is not valid.</exception>
  public static AudioOptions Parse(ReadOnlySpan<string> arguments) {
    var options = new AudioOptions(1600, 900, null);
    for (var index = 0; index < arguments.Length; index += 2) {
      var name = arguments[index];
      if (index + 1 == arguments.Length) { throw Invalid(name, "a known option followed by a value"); }

      var value = arguments[index + 1];
      options = name switch {
        "--size" => ParseSize(options, value),
        "--capture" => HasExtension(value, ".png") || HasExtension(value, ".wav")
          ? options with { Capture = value }
          : throw Invalid(name, "a file that ends in .png or .wav"),
        var _ => throw Invalid(name, "a known option")
      };
    }

    return options;
  }

  private static bool HasExtension(string? path, string extension)
    => string.Equals(Path.GetExtension(path), extension, StringComparison.OrdinalIgnoreCase);

  private static AudioOptions ParseSize(AudioOptions options, string value) {
    var parts = value.Split('x');
    if (parts.Length != 2) { throw Invalid("--size", "WIDTHxHEIGHT"); }

    return options with { Width = ParseNumber("--size", parts[0]), Height = ParseNumber("--size", parts[1]) };
  }

  private static int ParseNumber(string name, string value)
    => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= 1
      ? number
      : throw Invalid(name, "an integer of at least 1");

  private static FormatException Invalid(string name, string expected)
    => new($"{name}: expected {expected}.");
}
