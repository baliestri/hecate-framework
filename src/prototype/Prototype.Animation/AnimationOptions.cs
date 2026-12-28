// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Runtime.InteropServices;

namespace Prototype.Animation;

/// <summary>What was asked for on the command line.</summary>
/// <param name="Width">Width of the window or of the capture, in pixels.</param>
/// <param name="Height">Height of the window or of the capture, in pixels.</param>
/// <param name="Turns">Quarter turns that the camera starts with.</param>
/// <param name="Capture">File to save a frame to instead of opening the window, or null.</param>
/// <param name="Clip">Animation to start with.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct AnimationOptions(int Width, int Height, int Turns, string? Capture, PuppetClip Clip) {
  /// <summary>Moment to capture, counted from the start of the animation.</summary>
  public int CaptureMilliseconds { get; init; }

  /// <summary>Animation that a capture fades from, or null to have only one.</summary>
  public PuppetClip? From { get; private init; }

  /// <summary>Reads the arguments, which are names followed by values.</summary>
  /// <exception cref="FormatException">An option is unknown or its value is not valid.</exception>
  public static AnimationOptions Parse(ReadOnlySpan<string> arguments) {
    var options = new AnimationOptions(1600, 900, 0, null, PuppetClip.Idle);
    for (var index = 0; index < arguments.Length; index += 2) {
      var name = arguments[index];
      if (index + 1 == arguments.Length) { throw Invalid(name, "a known option followed by a value"); }

      var value = arguments[index + 1];
      options = name switch {
        "--size" => ParseSize(options, value),
        "--turns" => options with { Turns = ParseNumber(name, value, 0) },
        "--capture" => options with { Capture = value },
        "--time" => options with { CaptureMilliseconds = ParseNumber(name, value, 0) },
        "--from" => options with { From = ParseClip(name, value) },
        "--clip" => options with { Clip = ParseClip(name, value) },
        var _ => throw Invalid(name, "a known option")
      };
    }

    return options;
  }

  private static AnimationOptions ParseSize(AnimationOptions options, string value) {
    var parts = value.Split('x');
    if (parts.Length != 2) { throw Invalid("--size", "WIDTHxHEIGHT"); }

    return options with { Width = ParseNumber("--size", parts[0], 1), Height = ParseNumber("--size", parts[1], 1) };
  }

  // Compares with the names, because Enum.TryParse would also accept numbers.
  private static PuppetClip ParseClip(string name, string value) {
    foreach (var clip in Enum.GetValues<PuppetClip>())
      if (string.Equals($"{clip}".ToLowerInvariant(), value, StringComparison.Ordinal)) { return clip; }

    throw Invalid(name, "idle, walk, jump, or wave");
  }

  private static int ParseNumber(string name, string value, int minimum)
    => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= minimum
      ? number
      : throw Invalid(name, $"an integer of at least {minimum}");

  private static FormatException Invalid(string name, string expected)
    => new($"{name}: expected {expected}.");
}
