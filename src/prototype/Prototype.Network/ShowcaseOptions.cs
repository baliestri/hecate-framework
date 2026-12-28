// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using System.Net;
using System.Runtime.InteropServices;

namespace Prototype.Network;

/// <summary>What was asked for on the command line.</summary>
/// <param name="Mode">What the program does.</param>
/// <param name="Address">Address that a server listens on.</param>
/// <param name="Port">Port that a server listens on.</param>
/// <param name="Server">Address of the server that a client connects to.</param>
/// <param name="Version">Version of the protocol that a client says to speak.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ShowcaseOptions(Mode Mode, string Address, int Port, Uri Server, uint Version) {
  /// <summary>Port of a server when no other is given.</summary>
  public const int DEFAULT_PORT = 47800;

  private readonly static Uri _defaultServer = new($"ws://127.0.0.1:{DEFAULT_PORT}");

  /// <summary>Reads the arguments: a mode, and then names followed by values. Without any, it is the tour.</summary>
  /// <exception cref="FormatException">An option is unknown or its value is not valid.</exception>
  public static ShowcaseOptions Parse(ReadOnlySpan<string> arguments) {
    var mode = arguments switch {
      ["server", ..] => Mode.Server,
      ["client", ..] => Mode.Client,
      ["tour", ..] or [] => Mode.Tour,
      [var other, ..] => throw Invalid(other, "tour, server, or client")
    };
    var options = new ShowcaseOptions(mode, "127.0.0.1", DEFAULT_PORT, _defaultServer, CounterProtocol.VERSION);
    for (var index = 1; index < arguments.Length; index += 2) {
      var name = arguments[index];
      if (index + 1 == arguments.Length) { throw Invalid(name, "a known option followed by a value"); }

      var value = arguments[index + 1];
      options = name switch {
        "--address" when mode == Mode.Server => options with { Address = ParseAddress(value) },
        "--port" when mode == Mode.Server => options with { Port = ParsePort(value) },
        "--server" when mode == Mode.Client => options with { Server = ParseServer(value) },
        "--version" when mode == Mode.Client => options with { Version = ParseVersion(value) },
        var _ => throw Invalid(name, "a known option of this mode")
      };
    }

    return options;
  }

  private static string ParseAddress(string value)
    => IPAddress.TryParse(value, out var _) ? value : throw Invalid("--address", "an IP address of this computer");

  // Zero asks for any free port.
  private static int ParsePort(string value)
    => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var port) && port <= IPEndPoint.MaxPort
      ? port
      : throw Invalid("--port", $"an integer from 0 to {IPEndPoint.MaxPort}");

  private static Uri ParseServer(string value)
    => Uri.TryCreate(value, UriKind.Absolute, out var server) &&
       (string.Equals(server.Scheme, Uri.UriSchemeWs, StringComparison.Ordinal) ||
        string.Equals(server.Scheme, Uri.UriSchemeWss, StringComparison.Ordinal))
      ? server
      : throw Invalid("--server", $"an address such as {_defaultServer.OriginalString} or wss://example.org");

  private static uint ParseVersion(string value)
    => uint.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var version)
      ? version
      : throw Invalid("--version", "a positive integer");

  private static FormatException Invalid(string name, string expected)
    => new($"{name}: expected {expected}.");
}
