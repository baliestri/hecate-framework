// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Runtime.InteropServices;
using Sylphie.Graphics;

namespace Prototype.Effects;

/// <summary>What was asked for on the command line.</summary>
/// <param name="Width">Width of the window or of the capture, in pixels.</param>
/// <param name="Height">Height of the window or of the capture, in pixels.</param>
/// <param name="Preset">Scene that the showcase starts with.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct EffectOptions(int Width, int Height, ImageEffect Preset) {
  private const string OFF = "off";

  /// <summary>Occlusion in place of the one of the preset, or null.</summary>
  public AmbientOcclusion? AmbientOcclusion { get; private init; }

  /// <summary>Bloom in place of the one of the preset, or null.</summary>
  public Bloom? Bloom { get; private init; }

  /// <summary>Fog in place of the one of the preset, or null.</summary>
  public Fog? Fog { get; private init; }

  /// <summary>Quarter turns that the camera starts with.</summary>
  public int Turns { get; private init; }

  /// <summary>How much the camera starts zoomed in, or out when it is negative.</summary>
  public float Zoom { get; private init; }

  /// <summary>File to save a frame to instead of opening the window, or null.</summary>
  public string? Capture { get; private init; }

  /// <summary>Seconds to measure before closing, or null to stay open.</summary>
  public int? BenchmarkSeconds { get; private init; }

  /// <summary>Reads the arguments, which are names followed by values.</summary>
  /// <exception cref="FormatException">An option is unknown or its value is not valid.</exception>
  public static EffectOptions Parse(ReadOnlySpan<string> arguments) {
    var options = new EffectOptions(1600, 900, ImageEffect.Occlusion);
    for (var index = 0; index < arguments.Length; index += 2) {
      var name = arguments[index];
      if (index + 1 == arguments.Length) { throw Invalid(name, "a known option followed by a value"); }

      var value = arguments[index + 1];
      options = name switch {
        "--size" => ParseSize(options, value),
        "--preset" => options with { Preset = ParsePreset(value) },
        "--occlusion" => options with { AmbientOcclusion = ParseOcclusion(value) },
        "--bloom" => options with { Bloom = ParseBloom(value) },
        "--fog" => options with { Fog = ParseFog(value) },
        "--turns" => options with { Turns = ParseNumber(name, value, 0) },
        "--zoom" => options with { Zoom = ParseDecimal(value) ?? throw Invalid(name, "a number") },
        "--capture" => options with { Capture = value },
        "--benchmark" => options with { BenchmarkSeconds = ParseNumber(name, value, 1) },
        var _ => throw Invalid(name, "a known option")
      };
    }

    return options;
  }

  private static EffectOptions ParseSize(EffectOptions options, string value) {
    var parts = value.Split('x');
    if (parts.Length != 2) { throw Invalid("--size", "WIDTHxHEIGHT"); }

    return options with { Width = ParseNumber("--size", parts[0], 1), Height = ParseNumber("--size", parts[1], 1) };
  }

  private static ImageEffect ParsePreset(string value)
    => value switch {
      "occlusion" => ImageEffect.Occlusion,
      "bloom" => ImageEffect.Bloom,
      "fog" => ImageEffect.Fog,
      var _ => throw Invalid("--preset", "occlusion, bloom, or fog")
    };

  private static AmbientOcclusion ParseOcclusion(string value) {
    if (value is OFF) { return Sylphie.Graphics.AmbientOcclusion.Disabled; }

    return ParsePair(value) is (>= 0 and var radius, >= 0 and var strength)
      ? new AmbientOcclusion(radius, strength)
      : throw Invalid("--occlusion", "RADIUS,STRENGTH from 0, or off");
  }

  private static Bloom ParseBloom(string value) {
    if (value is OFF) { return Sylphie.Graphics.Bloom.Disabled; }

    return ParsePair(value) is (>= 0 and var threshold, >= 0 and var strength)
      ? new Bloom(threshold, strength)
      : throw Invalid("--bloom", "THRESHOLD,STRENGTH from 0, or off");
  }

  private static Fog ParseFog(string value) {
    if (value is OFF) { return Sylphie.Graphics.Fog.Disabled; }

    return ParsePair(value) is (>= 0 and var density, var start)
      ? new Fog(EffectMix.FogColor, density, start)
      : throw Invalid("--fog", "DENSITY,START with a density from 0, or off");
  }

  private static (float First, float Second)? ParsePair(string value) {
    var parts = value.Split(',');
    return parts.Length == 2 && ParseDecimal(parts[0]) is { } first && ParseDecimal(parts[1]) is { } second
      ? (first, second)
      : null;
  }

  private static float? ParseDecimal(string value) {
    const NumberStyles STYLE = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign;
    return float.TryParse(value, STYLE, CultureInfo.InvariantCulture, out var number) && float.IsFinite(number)
      ? number
      : null;
  }

  private static int ParseNumber(string name, string value, int minimum)
    => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= minimum
      ? number
      : throw Invalid(name, $"an integer of at least {minimum}");

  private static FormatException Invalid(string name, string expected)
    => new($"{name}: expected {expected}.");
}
