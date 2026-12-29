// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Runtime.InteropServices;

namespace Prototype.Particles;

/// <summary>What was asked for on the command line.</summary>
/// <param name="Width">Width of the window or of the capture, in pixels.</param>
/// <param name="Height">Height of the window or of the capture, in pixels.</param>
/// <param name="Preset">What the showcase starts with.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ParticleOptions(int Width, int Height, ParticlePreset Preset) {
  private readonly bool? _panel;

  /// <summary>Light to start with, or null for the one that suits the preset.</summary>
  public SceneLight? Light { get; private init; }

  /// <summary>Quarter turns that the camera starts with.</summary>
  public int Turns { get; private init; }

  /// <summary>How much the camera starts zoomed in, or out when it is negative.</summary>
  public int Zoom { get; private init; }

  /// <summary>Particles of the presets that are there to be measured.</summary>
  public int Count { get; private init; } = ParticleStage.DEFAULT_COUNT;

  /// <summary>Whether the particles have only their colors, without the image.</summary>
  public bool IsPlain { get; private init; }

  /// <summary>File to save a frame to instead of opening the window, or null.</summary>
  public string? Capture { get; private init; }

  /// <summary>Moment that the capture shows.</summary>
  public int CaptureMilliseconds { get; private init; } = 3000;

  /// <summary>Seconds to measure before closing, or null to stay open.</summary>
  public int? BenchmarkSeconds { get; private init; }

  /// <summary>
  ///   Whether to start with the panel. Unless it is asked for, it is only in a window that stays open, so that captures
  ///   and measures have nothing but the particles.
  /// </summary>
  public bool ShowsPanel {
    get => _panel ?? Capture is null && BenchmarkSeconds is null;
    private init => _panel = value;
  }

  /// <summary>Reads the arguments, which are names followed by values.</summary>
  /// <exception cref="FormatException">An option is unknown or its value is not valid.</exception>
  public static ParticleOptions Parse(ReadOnlySpan<string> arguments) {
    var options = new ParticleOptions(1600, 900, ParticlePreset.Fire);
    for (var index = 0; index < arguments.Length; index += 2) {
      var name = arguments[index];
      if (index + 1 == arguments.Length) { throw Invalid(name, "a known option followed by a value"); }

      var value = arguments[index + 1];
      options = name switch {
        "--size" => ParseSize(options, value),
        "--preset" => options with { Preset = ParseName<ParticlePreset>(name, value) },
        "--light" => options with { Light = ParseName<SceneLight>(name, value) },
        "--image" => options with { IsPlain = !ParseSwitch(name, value) },
        "--panel" => options with { ShowsPanel = ParseSwitch(name, value) },
        "--turns" => options with { Turns = ParseNumber(name, value, 0) },
        "--zoom" => options with { Zoom = ParseNumber(name, value, -100) },
        "--count" => options with { Count = ParseNumber(name, value, 1) },
        "--capture" => options with { Capture = value },
        "--time" => options with { CaptureMilliseconds = ParseNumber(name, value, 0) },
        "--benchmark" => options with { BenchmarkSeconds = ParseNumber(name, value, 1) },
        var _ => throw Invalid(name, "a known option")
      };
    }

    return options;
  }

  private static ParticleOptions ParseSize(ParticleOptions options, string value) {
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

  private static bool ParseSwitch(string name, string value)
    => value switch {
      "on" => true,
      "off" => false,
      var _ => throw Invalid(name, "on or off")
    };

  private static int ParseNumber(string name, string value, int minimum)
    => int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) &&
       number >= minimum
      ? number
      : throw Invalid(name, $"an integer of at least {minimum}");

  private static FormatException Invalid(string name, string expected)
    => new($"{name}: expected {expected}.");
}
