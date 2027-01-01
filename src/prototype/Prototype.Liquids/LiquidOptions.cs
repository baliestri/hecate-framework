// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using Sylphie.Graphics;

namespace Prototype.Liquids;

/// <summary>What was asked for on the command line.</summary>
/// <param name="Width">Width of the window or of the capture, in pixels.</param>
/// <param name="Height">Height of the window or of the capture, in pixels.</param>
/// <param name="Preset">What the showcase starts with.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct LiquidOptions(int Width, int Height, LiquidPreset Preset) {
  /// <summary>Effects that it starts with.</summary>
  public LiquidEffects Effects { get; private init; }

  /// <summary>Whether it starts with the liquids, or shows what is under them.</summary>
  public bool HasLiquids { get; private init; } = true;

  /// <summary>Whether corners are darker.</summary>
  public bool HasOcclusion { get; private init; } = true;

  /// <summary>Opacity of the wall and of the crates, from 0 to 1.</summary>
  public float Opacity { get; private init; } = 1;

  /// <summary>Part of the size of the window that the scene is drawn with, above 0 and up to 1.</summary>
  public float Resolution { get; private init; } = 1;

  /// <summary>Camera that it starts with.</summary>
  public LiquidView View { get; private init; }

  /// <summary>What lights the scene at the start.</summary>
  public LiquidLight Light { get; private init; }

  /// <summary>Water of the pond, before the values that were also asked for.</summary>
  public LiquidLook Look { get; private init; } = LiquidLook.Windy;

  private float? Clarity { get; init; }
  private float? Foam { get; init; }
  private float? FoamRoughness { get; init; }
  private float? Crests { get; init; }
  private float? Ripples { get; init; }
  private float? Shine { get; init; }
  private float? PixelsPerMeter { get; init; }

  /// <summary>Meters per second of the river.</summary>
  public float Speed { get; private init; } = 1;

  /// <summary>Meters that the river already went at the start.</summary>
  public double Shift { get; private init; }

  /// <summary>Quarter turns that the camera starts with.</summary>
  public int Turns { get; private init; }

  /// <summary>How much the camera starts zoomed in, or out when it is negative.</summary>
  public float Zoom { get; private init; } = 2;

  /// <summary>File to save a frame to instead of opening the window, or null.</summary>
  public string? Capture { get; private init; }

  /// <summary>Moment that the capture shows.</summary>
  public int CaptureMilliseconds { get; private init; }

  /// <summary>Seconds to measure before closing, or null to stay open.</summary>
  public int? BenchmarkSeconds { get; private init; }

  /// <summary>Returns the water of the pond that was asked for.</summary>
  public Liquid CreateWater() {
    var water = WaterMix.Create(Look);
    return water with {
      Clarity = Clarity ?? water.Clarity, Foam = Foam ?? water.Foam,
      FoamRoughness = FoamRoughness ?? water.FoamRoughness, Crests = Crests ?? water.Crests,
      Ripples = Ripples ?? water.Ripples, Shine = Shine ?? water.Shine, PixelsPerMeter = PixelsPerMeter ?? 0
    };
  }

  /// <summary>Reads the arguments, which are names followed by values.</summary>
  /// <exception cref="FormatException">An option is unknown or its value is not valid.</exception>
  public static LiquidOptions Parse(ReadOnlySpan<string> arguments) {
    var options = new LiquidOptions(1600, 900, LiquidPreset.Pond);
    for (var index = 0; index < arguments.Length; index += 2) {
      var name = arguments[index];
      if (index + 1 == arguments.Length) { throw Invalid(name, "a known option followed by a value"); }

      var value = arguments[index + 1];
      options = name switch {
        "--size" => ParseSize(options, value),
        "--preset" => options with { Preset = ParseName<LiquidPreset>(name, value) },
        "--effects" => options with { Effects = ParseName<LiquidEffects>(name, value) },
        "--liquids" => options with { HasLiquids = ParseChoice(name, value, "on", "off") },
        "--occlusion" => options with { HasOcclusion = ParseChoice(name, value, "on", "off") },
        "--opacity" => options with { Opacity = ParseDecimal(name, value, 0f, 1) },
        "--look" => options with { Look = ParseName<LiquidLook>(name, value) },
        "--clarity" => options with { Clarity = ParseDecimal(name, value, 0f, 100) },
        "--foam" => options with { Foam = ParseDecimal(name, value, 0f, 100) },
        "--roughness" => options with { FoamRoughness = ParseDecimal(name, value, 0f, 1) },
        "--crests" => options with { Crests = ParseDecimal(name, value, 0f, 1) },
        "--ripples" => options with { Ripples = ParseDecimal(name, value, 0f, 1) },
        "--shine" => options with { Shine = ParseDecimal(name, value, 0f, 100) },
        "--pixels" => options with { PixelsPerMeter = ParseDecimal(name, value, 0f, 1000) },
        "--speed" => options with { Speed = ParseDecimal(name, value, 0f, 100) },
        "--shift" => options with { Shift = ParseDecimal(name, value, -1e9, 1e9) },
        "--camera" => options with { View = ParseName<LiquidView>(name, value) },
        "--light" => options with { Light = ParseName<LiquidLight>(name, value) },
        "--resolution" => options with { Resolution = ParseDecimal(name, value, 0.1f, 1) },
        "--turns" => options with { Turns = ParseNumber(name, value, 0) },
        "--zoom" => options with { Zoom = ParseDecimal(name, value, -100f, 100) },
        "--capture" => options with { Capture = value },
        "--time" => options with { CaptureMilliseconds = ParseNumber(name, value, 0) },
        "--benchmark" => options with { BenchmarkSeconds = ParseNumber(name, value, 1) },
        var _ => throw Invalid(name, "a known option")
      };
    }

    return options;
  }

  private static LiquidOptions ParseSize(LiquidOptions options, string value) {
    var parts = value.Split('x');
    if (parts.Length != 2) { throw Invalid("--size", "WIDTHxHEIGHT"); }

    return options with { Width = ParseNumber("--size", parts[0], 1), Height = ParseNumber("--size", parts[1], 1) };
  }

  /// <summary>Accepts the names of an enumeration in lower case.</summary>
  private static T ParseName<T>(string option, string value) where T : struct, Enum {
    foreach (var known in Enum.GetValues<T>())
      if (string.Equals(value, known.ToString().ToLowerInvariant(), StringComparison.Ordinal)) { return known; }

    throw Invalid(option, string.Join(", ", Enum.GetNames<T>()).ToLowerInvariant());
  }

  /// <summary>Returns whether the value is the first of two words.</summary>
  private static bool ParseChoice(string name, string value, string first, string second) {
    if (string.Equals(value, first, StringComparison.Ordinal)) { return true; }

    return string.Equals(value, second, StringComparison.Ordinal)
      ? false
      : throw Invalid(name, $"{first} or {second}");
  }

  private static T ParseDecimal<T>(string name, string value, T minimum, T maximum) where T : IFloatingPoint<T> {
    const NumberStyles STYLE = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign;
    return T.TryParse(value, STYLE, CultureInfo.InvariantCulture, out var number) && number >= minimum &&
           number <= maximum
      ? number
      : throw Invalid(name, string.Create(CultureInfo.InvariantCulture, $"a number from {minimum} to {maximum}"));
  }

  private static int ParseNumber(string name, string value, int minimum)
    => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= minimum
      ? number
      : throw Invalid(name, $"an integer of at least {minimum}");

  private static FormatException Invalid(string name, string expected)
    => new($"{name}: expected {expected}.");
}
