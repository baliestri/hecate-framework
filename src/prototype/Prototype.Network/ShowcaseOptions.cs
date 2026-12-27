// Copyright (c) Bruno Sales <me@baliestri.dev>. All rights reserved.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Net;
using System.Runtime.InteropServices;

namespace Prototype.Network;

/// <summary>What was asked for on the command line.</summary>
/// <param name="Mode">What the program does.</param>
/// <param name="Address">Address to listen on, or name or address of the server to connect to.</param>
/// <param name="Port">Port to listen on or to connect to.</param>
/// <param name="Version">Version of the protocol that a client says to speak.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ShowcaseOptions(Mode Mode, string Address, int Port, uint Version) {
  /// <summary>Port of a server and of its clients when no other is given.</summary>
  public const int DEFAULT_PORT = 47800;

  /// <summary>Reads the arguments: a mode, and then names followed by values. Without any, it is the tour.</summary>
  /// <exception cref="FormatException">An option is unknown or its value is not valid.</exception>
  public static ShowcaseOptions Parse(ReadOnlySpan<string> arguments) {
    var mode = arguments switch {
      ["server", ..] => Mode.Server,
      ["client", ..] => Mode.Client,
      ["tour", ..] or [] => Mode.Tour,
      [var other, ..] => throw Invalid(other, "tour, server, or client")
    };
    var options = new ShowcaseOptions(mode, "127.0.0.1", DEFAULT_PORT, CounterProtocol.VERSION);
    for (var index = 1; index < arguments.Length; index += 2) {
      var name = arguments[index];
      if (index + 1 == arguments.Length) { throw Invalid(name, "a known option followed by a value"); }

      var value = arguments[index + 1];
      options = name switch {
        "--address" when mode != Mode.Tour => options with { Address = ParseAddress(mode, value) },
        "--port" when mode != Mode.Tour => options with { Port = ParsePort(mode, value) },
        "--version" when mode == Mode.Client => options with { Version = ParseVersion(value) },
        var _ => throw Invalid(name, "a known option of this mode")
      };
    }

    return options;
  }

  private static string ParseAddress(Mode mode, string value)
    => mode == Mode.Client || IPAddress.TryParse(value, out var _)
      ? value
      : throw Invalid("--address", "an IP address of this computer");

  private static int ParsePort(Mode mode, string value) {
    // Zero asks for any free port, which only makes sense to listen on.
    var minimum = mode == Mode.Server ? 0 : 1;
    return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var port) &&
           port >= minimum &&
           port <= IPEndPoint.MaxPort
      ? port
      : throw Invalid("--port", $"an integer from {minimum} to {IPEndPoint.MaxPort}");
  }

  private static uint ParseVersion(string value)
    => uint.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var version)
      ? version
      : throw Invalid("--version", "a positive integer");

  private static FormatException Invalid(string name, string expected)
    => new($"{name}: expected {expected}.");
}
