// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Collections.Immutable;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Prototype.Hd2d;

/// <summary>What was asked for on the command line.</summary>
/// <param name="Width">Width of the window or of the capture, in pixels.</param>
/// <param name="Height">Height of the window or of the capture, in pixels.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct VillageOptions(int Width, int Height) {
  /// <summary>Whether it starts at night.</summary>
  public bool IsNight { get; private init; }

  /// <summary>Whether it has the camera with perspective.</summary>
  public bool HasPerspective { get; private init; }

  /// <summary>Whether it rains from the start.</summary>
  public bool IsRaining { get; private init; }

  /// <summary>How many particles are born, as a percentage of what the effects say.</summary>
  public int Particles { get; private init; } = 100;

  /// <summary>The effects of the image that start on.</summary>
  public ImmutableArray<ImageEffect> Effects { get; private init; } = [.. Enum.GetValues<ImageEffect>()];

  /// <summary>Strength of the glow, as a percentage of the one of the <see cref="Looks" />.</summary>
  public int Bloom { get; private init; } = 100;

  /// <summary>Density of the fog, as a percentage of the one of the <see cref="Looks" />.</summary>
  public int Fog { get; private init; } = 100;

  /// <summary>Size of the pixels of the village.</summary>
  public PixelSize Pixels { get; private init; }

  /// <summary>Whether the windows have glass and the buildings vanish.</summary>
  public bool HasTransparency { get; private init; } = true;

  /// <summary>Page of the panel that starts visible, or null to hide the panel.</summary>
  public PanelPage? Panel { get; private init; }

  /// <summary>Quarter turns that the camera starts with.</summary>
  public int Turns { get; private init; }

  /// <summary>How much the camera starts zoomed in, or out when it is negative.</summary>
  public int Zoom { get; private init; }

  /// <summary>Where the character starts, as X and Z.</summary>
  public Vector2 Place { get; private init; } = Village.Start;

  /// <summary>Where the character looks at first, in degrees, as in <see cref="Views" />.</summary>
  public int Facing { get; private init; } = 45;

  /// <summary>
  ///   Where the character walks to on the screen during a capture, with X to the right and Y to the top.
  /// </summary>
  public Vector2 Walk { get; private init; }

  /// <summary>File to save a frame to instead of opening the window, or null.</summary>
  public string? Capture { get; private init; }

  /// <summary>How long to measure frames before the program ends, or null to not measure.</summary>
  public int? BenchmarkSeconds { get; private init; }

  /// <summary>Moment that the capture shows, and that the benchmark starts at.</summary>
  public int CaptureMilliseconds { get; private init; } = 3000;

  /// <summary>Reads the arguments, which are names followed by values.</summary>
  /// <exception cref="FormatException">An option is unknown or its value is not valid.</exception>
  public static VillageOptions Parse(ReadOnlySpan<string> arguments) {
    var options = new VillageOptions(1600, 900);
    for (var index = 0; index < arguments.Length; index += 2) {
      var name = arguments[index];
      if (index + 1 == arguments.Length) { throw Invalid(name, "a known option followed by a value"); }

      var value = arguments[index + 1];
      options = name switch {
        "--size" => ParseSize(options, value),
        "--light" => options with { IsNight = ParseChoice(name, value, "day", "night") },
        "--camera" => options with { HasPerspective = ParseChoice(name, value, "orbit", "perspective") },
        "--rain" => options with { IsRaining = ParseChoice(name, value, "off", "on") },
        "--particles" => options with { Particles = ParseNumber(name, value, 0, 200) },
        "--effects" => options with { Effects = ParseEffects(value) },
        "--bloom" => options with { Bloom = ParseNumber(name, value, 0, 200) },
        "--fog" => options with { Fog = ParseNumber(name, value, 0, 200) },
        "--pixels" => options with { Pixels = ParsePixels(value) },
        "--transparency" => options with { HasTransparency = ParseChoice(name, value, "off", "on") },
        "--panel" => options with { Panel = ParsePanel(value) },
        "--turns" => options with { Turns = ParseNumber(name, value, 0) },
        "--zoom" => options with { Zoom = ParseNumber(name, value, -100) },
        "--place" => options with { Place = ParsePlace(value) },
        "--facing" => options with { Facing = ParseNumber(name, value, 0) % 360 },
        "--walk" => options with { Walk = ParsePoint(name, value, "X,Y, to the right and to the top") },
        "--capture" => options with { Capture = value },
        "--benchmark" => options with { BenchmarkSeconds = ParseNumber(name, value, 1) },
        "--time" => options with { CaptureMilliseconds = ParseNumber(name, value, 0) },
        var _ => throw Invalid(name, "a known option")
      };
    }

    return options;
  }

  private static VillageOptions ParseSize(VillageOptions options, string value) {
    var parts = value.Split('x');
    if (parts.Length != 2) { throw Invalid("--size", "WIDTHxHEIGHT"); }

    return options with { Width = ParseNumber("--size", parts[0], 1), Height = ParseNumber("--size", parts[1], 1) };
  }

  private static ImmutableArray<ImageEffect> ParseEffects(string value) {
    return value switch {
      "all" => [.. Enum.GetValues<ImageEffect>()],
      "none" => [],
      var _ => [.. value.Split(',').Select(ParseEffect)]
    };

    static ImageEffect ParseEffect(string name) {
      return name switch {
        "occlusion" => ImageEffect.Occlusion,
        "bloom" => ImageEffect.Bloom,
        "fog" => ImageEffect.Fog,
        "air" => ImageEffect.Air,
        "focus" => ImageEffect.Focus,
        "colors" => ImageEffect.Colors,
        var _ => throw Invalid("--effects",
          "all, none, or some of occlusion, bloom, fog, air, focus, and colors, with commas between them")
      };
    }
  }

  private static PanelPage? ParsePanel(string value)
    => value switch {
      "off" => null,
      "scene" => PanelPage.Scene,
      "effects" => PanelPage.Effects,
      var _ => throw Invalid("--panel", "off, scene, or effects")
    };

  private static PixelSize ParsePixels(string value)
    => value switch {
      "window" => PixelSize.Window,
      "half" => PixelSize.Half,
      "large" => PixelSize.Large,
      var _ => throw Invalid("--pixels", "window, half, or large")
    };

  private static Vector2 ParsePlace(string value) {
    var place = ParsePoint("--place", value, "X,Z, in meters");
    return Village.IsFree(place) ? place : throw Invalid("--place", "a point where nothing is");
  }

  private static Vector2 ParsePoint(string name, string value, string expected) {
    var parts = value.Split(',');
    return parts.Length == 2 && TryRead(parts[0], out var first) && TryRead(parts[1], out var second)
      ? new Vector2(first, second)
      : throw Invalid(name, expected);

    static bool TryRead(string text, out float number) {
      return float.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
        CultureInfo.InvariantCulture, out number) && float.IsFinite(number);
    }
  }

  /// <summary>Whether a value is the second of the two that an option has.</summary>
  private static bool ParseChoice(string name, string value, string first, string second) {
    if (string.Equals(value, second, StringComparison.Ordinal)) { return true; }

    return string.Equals(value, first, StringComparison.Ordinal)
      ? false
      : throw Invalid(name, $"{first} or {second}");
  }

  private static int ParseNumber(string name, string value, int minimum, int maximum = int.MaxValue)
    => int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) &&
       number >= minimum && number <= maximum
      ? number
      : throw Invalid(name,
        maximum == int.MaxValue ? $"an integer of at least {minimum}" : $"an integer from {minimum} to {maximum}");

  private static FormatException Invalid(string name, string expected)
    => new($"{name}: expected {expected}.");
}
