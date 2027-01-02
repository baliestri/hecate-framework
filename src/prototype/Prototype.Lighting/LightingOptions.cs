// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using Hecate.Graphics;

namespace Prototype.Lighting;

/// <summary>What was asked for on the command line.</summary>
/// <param name="Width">Width of the window or of the capture, in pixels.</param>
/// <param name="Height">Height of the window or of the capture, in pixels.</param>
/// <param name="Preset">Lighting that the showcase starts with.</param>
/// <param name="Turns">Quarter turns that the camera starts with.</param>
/// <param name="Capture">File to save a frame to instead of opening the window, or null.</param>
/// <param name="CaptureMilliseconds">Moment that the capture shows.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct LightingOptions(
  int Width,
  int Height,
  LightPreset Preset,
  int Turns,
  string? Capture,
  int CaptureMilliseconds
) {
  /// <summary>Point of the ground that the camera starts looking at, as X and Z.</summary>
  public Vector2 Target { get; private init; }

  /// <summary>How much the camera starts zoomed in, or out when it is negative.</summary>
  public float Zoom { get; private init; }

  /// <summary>Lamps that <see cref="LightPreset.Lamps" /> has.</summary>
  public int Lamps { get; private init; } = LightingScene.DEFAULT_LAMPS;

  /// <summary>Opacity that the shapes of <see cref="LightPreset.Fade" /> keep, or null to follow the time.</summary>
  public float? Opacity { get; private init; }

  /// <summary>Air of every preset.</summary>
  public Air Air { get; private init; }

  /// <summary>Seconds to measure before closing, or null to stay open.</summary>
  public int? BenchmarkSeconds { get; private init; }

  /// <summary>Reads the arguments, which are names followed by values.</summary>
  /// <exception cref="FormatException">An option is unknown or its value is not valid.</exception>
  public static LightingOptions Parse(ReadOnlySpan<string> arguments) {
    var options = new LightingOptions(1600, 900, LightPreset.Day, 0, null, 0);
    for (var index = 0; index < arguments.Length; index += 2) {
      var name = arguments[index];
      if (index + 1 == arguments.Length) { throw Invalid(name, "a known option followed by a value"); }

      var value = arguments[index + 1];
      options = name switch {
        "--size" => ParseSize(options, value),
        "--preset" => options with { Preset = ParsePreset(value) },
        "--turns" => options with { Turns = ParseNumber(name, value, 0) },
        "--target" => options with { Target = ParseTarget(value) },
        "--zoom" => options with { Zoom = ParseDecimal(value) ?? throw Invalid(name, "a number") },
        "--capture" => options with { Capture = value },
        "--time" => options with { CaptureMilliseconds = ParseNumber(name, value, 0) },
        "--lamps" => options with { Lamps = ParseNumber(name, value, 1, RenderFrame.MAXIMUM_LIGHTS) },
        "--opacity" => options with { Opacity = ParseOpacity(value) },
        "--air" => options with { Air = ParseAir(value) },
        "--benchmark" => options with { BenchmarkSeconds = ParseNumber(name, value, 1) },
        var _ => throw Invalid(name, "a known option")
      };
    }

    return options;
  }

  private static LightingOptions ParseSize(LightingOptions options, string value) {
    var parts = value.Split('x');
    if (parts.Length != 2) { throw Invalid("--size", "WIDTHxHEIGHT"); }

    return options with { Width = ParseNumber("--size", parts[0], 1), Height = ParseNumber("--size", parts[1], 1) };
  }

  private static LightPreset ParsePreset(string value)
    => value switch {
      "day" => LightPreset.Day,
      "dusk" => LightPreset.Dusk,
      "night" => LightPreset.Night,
      "wide" => LightPreset.Wide,
      "lamps" => LightPreset.Lamps,
      "fade" => LightPreset.Fade,
      var _ => throw Invalid("--preset", "day, dusk, night, wide, lamps, or fade")
    };

  private static Vector2 ParseTarget(string value) {
    var parts = value.Split(',');
    return parts.Length == 2 && ParseDecimal(parts[0]) is { } x && ParseDecimal(parts[1]) is { } z
      ? new Vector2(x, z)
      : throw Invalid("--target", "X,Z in meters");
  }

  private static Air ParseAir(string value) {
    if (value is "off") { return Air.Disabled; }

    var numbers = value.Split(',').Select(ParseDecimal).ToArray();
    return numbers is [>= 0 and var density, { } bottom, { } top] && top > bottom
      ? new Air(Vector3.One, density, bottom, top)
      : throw Invalid("--air", "DENSITY,BOTTOM,TOP with a density from 0 and a top above the bottom, or off");
  }

  private static float ParseOpacity(string value)
    => ParseDecimal(value) is >= 0 and <= 1 and var opacity
      ? opacity
      : throw Invalid("--opacity", "a number from 0 to 1");

  private static float? ParseDecimal(string value) {
    const NumberStyles STYLE = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign;
    return float.TryParse(value, STYLE, CultureInfo.InvariantCulture, out var number) && float.IsFinite(number)
      ? number
      : null;
  }

  private static int ParseNumber(string name, string value, int minimum, int maximum = int.MaxValue)
    => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= minimum &&
       number <= maximum
      ? number
      : throw Invalid(name,
        maximum == int.MaxValue ? $"an integer of at least {minimum}" : $"an integer from {minimum} to {maximum}");

  private static FormatException Invalid(string name, string expected)
    => new($"{name}: expected {expected}.");
}
