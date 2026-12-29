// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;

namespace Prototype.Network;

/// <summary>What the player may write.</summary>
/// <param name="client">Receives the commands.</param>
/// <param name="write">Receives the answers.</param>
public sealed class ClientCommands(CounterClient client, Action<string> write) {
  private const int INVALID_ADD = CounterProtocol.LARGEST_ADD + 1;

  /// <summary>Every command, to show to a person.</summary>
  public readonly static string Help = string.Create(CultureInfo.InvariantCulture,
    $"Commands: add AMOUNT (up to {CounterProtocol.LARGEST_ADD}, or negative to take), ping, bad, quit.");

  /// <summary>Runs a line, and returns false when the program should end.</summary>
  public bool Run(string line) {
    ArgumentNullException.ThrowIfNull(line);
    switch (line.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries)) {
      case []:
        return true;
      case ["quit"]:
        return false;
      case ["add", var text] when int.TryParse(text, CultureInfo.InvariantCulture, out var amount) &&
                                  amount is not 0 and >= -CounterProtocol.LARGEST_ADD and
                                    <= CounterProtocol.LARGEST_ADD:
        Add(amount);
        return true;
      case ["bad"]:
        // The server refuses to read this amount, and ends the connection.
        Add(INVALID_ADD);
        return true;
      case ["ping"]:
        write(client.Latency is { } latency
          ? string.Create(CultureInfo.InvariantCulture, $"The ping is {latency.TotalMilliseconds:0.0} ms.")
          : "There is no ping yet.");
        return true;
      default:
        write(Help);
        return true;
    }
  }

  private void Add(int amount) {
    if (!client.Add(amount)) { write($"There is no one to ask now. The client is {client.State}."); }
  }
}
