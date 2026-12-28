// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;

namespace Prototype.Network;

/// <summary>What the person who runs the server may write.</summary>
/// <param name="server">Receives the commands.</param>
/// <param name="write">Receives the answers.</param>
public sealed class ServerCommands(CounterServer server, Action<string> write) {
  /// <summary>Every command, to show to a person.</summary>
  public const string HELP = "Commands: kick PLAYER, stop.";

  /// <summary>Runs a line, and returns false when the program should end.</summary>
  public bool Run(string line) {
    ArgumentNullException.ThrowIfNull(line);
    switch (line.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries)) {
      case []:
        return true;
      case ["stop"]:
        return false;
      case ["kick", var text] when int.TryParse(text, CultureInfo.InvariantCulture, out var player):
        if (!server.Kick(player)) { write($"There is no player {player}."); }

        return true;
      default:
        write(HELP);
        return true;
    }
  }
}
