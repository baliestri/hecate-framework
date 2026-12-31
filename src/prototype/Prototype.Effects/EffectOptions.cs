// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using Sylphie.Assets;
using Sylphie.Core;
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

  /// <summary>Depth of field in place of the one of the preset, or null.</summary>
  public DepthOfField? DepthOfField { get; private init; }

  /// <summary>Shape of the blur, which is the disc unless another one was asked for.</summary>
  public BlurShape Shape { get; private init; }

  /// <summary>Changes of the colors in place of the ones of the preset, or null.</summary>
  public ColorGrading? ColorGrading { get; private init; }

  /// <summary>Air in place of the one of the preset, or null.</summary>
  public Air? Air { get; private init; }

  /// <summary>Color tables to start with, or null.</summary>
  public TableChoice? Table { get; private init; }

  /// <summary>Size at which the scene is drawn.</summary>
  public SceneResolution Resolution { get; private init; }

  /// <summary>Whether it starts with the camera with perspective.</summary>
  public bool HasPerspective { get; private init; }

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
        "--focus" => options with { DepthOfField = ParseFocus(value) },
        "--shape" => options with { Shape = ParseShape(value) },
        "--grading" => options with { ColorGrading = ParseGrading(value) },
        "--table" => options with { Table = ParseTable(value) },
        "--air" => options with { Air = ParseAir(value) },
        "--resolution" => options with { Resolution = ParseResolution(value) },
        "--camera" => options with { HasPerspective = ParseCamera(value) },
        "--turns" => options with { Turns = ParseNumber(name, value, 0) },
        "--zoom" => options with { Zoom = ParseDecimal(value) ?? throw Invalid(name, "a number") },
        "--capture" => options with { Capture = value },
        "--benchmark" => options with { BenchmarkSeconds = ParseNumber(name, value, 1) },
        var _ => throw Invalid(name, "a known option")
      };
    }

    return options;
  }

  private static bool ParseCamera(string value)
    => value switch {
      "orbit" => false,
      "perspective" => true,
      var _ => throw Invalid("--camera", "orbit or perspective")
    };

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
      "focus" => ImageEffect.DepthOfField,
      "grading" => ImageEffect.ColorGrading,
      "air" => ImageEffect.Air,
      var _ => throw Invalid("--preset", "occlusion, bloom, fog, focus, grading, or air")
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

  private static DepthOfField ParseFocus(string value) {
    if (value is OFF) { return Sylphie.Graphics.DepthOfField.Disabled; }

    return ParseDecimals(value) is [>= 0 and var distance, >= 0 and var range, >= 0 and var strength]
      ? new DepthOfField(distance, range, strength)
      : throw Invalid("--focus", "DISTANCE,RANGE,STRENGTH from 0, or off");
  }

  private static BlurShape ParseShape(string value) {
    if (value is "disc") { return BlurShape.Disc; }

    var parts = value.Split(',');
    var degrees = parts.Length == 1 ? 0 : ParseDecimal(parts[1]);
    return parts.Length <= 2 &&
           degrees is { } known &&
           int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var sides) &&
           sides is >= BlurShape.LEAST_SIDES and <= BlurShape.GREATEST_SIDES
      ? new BlurShape(sides, float.DegreesToRadians(known))
      : throw Invalid("--shape",
        $"disc, or SIDES from {BlurShape.LEAST_SIDES} to {BlurShape.GREATEST_SIDES}, with or without ,DEGREES");
  }

  private static ColorGrading ParseGrading(string value) {
    if (value is OFF) { return Sylphie.Graphics.ColorGrading.Disabled; }

    var parts = value.Split(',');
    var tint = parts is [var _, var _, var _, var color, var amount]
      ? ParseTint(color, amount)
      : parts.Length == 3
        ? Vector4.Zero
        : null;
    return tint is { } known && ParseDecimals(string.Join(',', parts[..3])) is
      [>= -10 and <= 10 and var exposure, >= -1 and <= 1 and var contrast, >= -1 and <= 1 and var saturation]
      ? new ColorGrading(exposure, contrast, saturation, known)
      : throw Invalid("--grading",
        "EXPOSURE,CONTRAST,SATURATION from -10 to 10 and from -1 to 1, with or without ,RRGGBB,AMOUNT from 0 to 1, or off");
  }

  private static TableChoice? ParseTable(string value) {
    if (value is OFF) { return null; }

    return value.Split(',') switch {
      [var name] when IsTable(name) => new TableChoice(name),
      [var first, var second, var part] when IsTable(first) &&
                                             IsTable(second) &&
                                             ParseDecimal(part) is >= 0 and <= 1 and var blend =>
        new TableChoice(first, second, blend),
      var _ => throw Invalid("--table",
        $"{string.Join(", ", Looks.Names)}, or the path of a .cube file, or two of them and a blend from 0 to 1, or off")
    };

    static bool IsTable(string name) {
      return Looks.Names.Contains(name, StringComparer.Ordinal) ||
             name.EndsWith(".cube", StringComparison.OrdinalIgnoreCase);
    }
  }

  private static Air ParseAir(string value) {
    if (value is OFF) { return Sylphie.Graphics.Air.Disabled; }

    return ParseDecimals(value) is [>= 0 and var density, var bottom, var top] && top > bottom
      ? new Air(Vector3.One, density, bottom, top)
      : throw Invalid("--air", "DENSITY,BOTTOM,TOP with a density from 0 and a top above the bottom, or off");
  }

  private static SceneResolution ParseResolution(string value) {
    const string NEAREST = ",nearest";
    var filter = value.EndsWith(NEAREST, StringComparison.Ordinal) ? ImageFilter.Nearest : ImageFilter.Linear;
    var size = filter is ImageFilter.Nearest ? value[..^NEAREST.Length] : value;
    if (size.EndsWith('p')) {
      return int.TryParse(size[..^1], NumberStyles.None, CultureInfo.InvariantCulture, out var height) && height > 0
        ? SceneResolution.FromHeight(height, filter)
        : throw InvalidResolution();
    }

    return ParseDecimal(size) is > 0 and <= 1 and var scale
      ? SceneResolution.FromScale(scale, filter)
      : throw InvalidResolution();

    static FormatException InvalidResolution() {
      return Invalid("--resolution",
        "a part of the window above 0 and up to 1, or a height such as 360p, with or without ,nearest");
    }
  }

  private static Vector4? ParseTint(string color, string amount)
    => color.Length == 6 &&
       uint.TryParse(color, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb) &&
       ParseDecimal(amount) is >= 0 and <= 1 and var known
      ? LinearColor.FromRgb(rgb) with { W = known }
      : null;

  private static (float First, float Second)? ParsePair(string value)
    => ParseDecimals(value) is [var first, var second] ? (first, second) : null;

  /// <summary>Returns the numbers between commas, or none when one of them is not valid.</summary>
  private static float[] ParseDecimals(string value) {
    var numbers = value.Split(',').Select(ParseDecimal).ToArray();
    return numbers.Contains(null) ? [] : [.. numbers.Select(number => number.GetValueOrDefault())];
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
