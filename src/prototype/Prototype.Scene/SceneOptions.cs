// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Prototype.Scene;

/// <summary>What was asked for on the command line.</summary>
/// <param name="Width">Width of the window or of the capture, in pixels.</param>
/// <param name="Height">Height of the window or of the capture, in pixels.</param>
/// <param name="Turns">Quarter turns that the camera starts with.</param>
/// <param name="Capture">File to save a frame to instead of opening the window, or null.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct SceneOptions(int Width, int Height, int Turns, string? Capture) {
  /// <summary>How long to measure before closing, or null to stay open.</summary>
  public int? BenchmarkSeconds { get; private init; }

  /// <summary>Simulated time before a capture.</summary>
  public int CaptureMilliseconds { get; private init; }

  /// <summary>Where the pointer is in a capture, from (0, 0) to (1, 1), or null without one.</summary>
  public Vector2? Pointer { get; private init; }

  /// <summary>Scene to start with.</summary>
  public Landmark Landmark { get; private init; }

  /// <summary>Whether it starts with the camera with perspective.</summary>
  public bool HasPerspective { get; private init; }

  /// <summary>Milliseconds to wait before each file.</summary>
  public int DelayMilliseconds { get; private init; }

  /// <summary>How many times to change the scene before closing, or null to stay open.</summary>
  public int? Reloads { get; private init; }

  /// <summary>Reads the arguments, which are names followed by values.</summary>
  /// <exception cref="FormatException">An option is unknown or its value is not valid.</exception>
  public static SceneOptions Parse(ReadOnlySpan<string> arguments) {
    var options = new SceneOptions(1600, 900, 0, null);
    for (var index = 0; index < arguments.Length; index += 2) {
      var name = arguments[index];
      if (index + 1 == arguments.Length) { throw Invalid(name, "a known option followed by a value"); }

      var value = arguments[index + 1];
      options = name switch {
        "--size" => ParseSize(options, value),
        "--turns" => options with { Turns = ParseNumber(name, value, 0) },
        "--capture" => options with { Capture = value },
        "--time" => options with { CaptureMilliseconds = ParseNumber(name, value, 0) },
        "--benchmark" => options with { BenchmarkSeconds = ParseNumber(name, value, 1) },
        "--pointer" => options with { Pointer = ParsePointer(value) },
        "--scene" => options with { Landmark = ParseLandmark(value) },
        "--camera" => options with { HasPerspective = ParseCamera(value) },
        "--delay" => options with { DelayMilliseconds = ParseNumber(name, value, 0) },
        "--reload" => options with { Reloads = ParseNumber(name, value, 1) },
        var _ => throw Invalid(name, "a known option")
      };
    }

    return options;
  }

  private static SceneOptions ParseSize(SceneOptions options, string value) {
    var parts = value.Split('x');
    if (parts.Length != 2) { throw Invalid("--size", "WIDTHxHEIGHT"); }

    return options with { Width = ParseNumber("--size", parts[0], 1), Height = ParseNumber("--size", parts[1], 1) };
  }

  private static Landmark ParseLandmark(string value)
    => value switch {
      "tower" => Landmark.Tower,
      "arch" => Landmark.Arch,
      var _ => throw Invalid("--scene", "tower or arch")
    };

  private static bool ParseCamera(string value)
    => value switch {
      "orbit" => false,
      "perspective" => true,
      var _ => throw Invalid("--camera", "orbit or perspective")
    };

  private static Vector2 ParsePointer(string value) {
    var parts = value.Split(',');
    return parts.Length == 2 && ParsePart(parts[0]) is { } x && ParsePart(parts[1]) is { } y
      ? new Vector2(x, y)
      : throw Invalid("--pointer", "X,Y with each one from 0 to 1");
  }

  private static float? ParsePart(string value)
    => float.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) &&
       number is >= 0 and <= 1
      ? number
      : null;

  private static int ParseNumber(string name, string value, int minimum)
    => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= minimum
      ? number
      : throw Invalid(name, $"an integer of at least {minimum}");

  private static FormatException Invalid(string name, string expected)
    => new($"{name}: expected {expected}.");
}
