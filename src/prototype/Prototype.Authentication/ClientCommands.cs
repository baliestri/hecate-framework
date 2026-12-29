// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Authentication;

/// <summary>What the player may write.</summary>
/// <param name="client">Receives the commands.</param>
/// <param name="write">Receives the answers.</param>
public sealed class ClientCommands(AuthenticationClient client, Action<string> write) {
  /// <summary>Every command, to show to a person.</summary>
  public const string HELP = "Commands: login NAME PASSWORD, who, logout, quit.";

  /// <summary>Runs a line, and returns false when the program should end.</summary>
  public bool Run(string line) {
    ArgumentNullException.ThrowIfNull(line);
    var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (words.Length == 0) { return true; }

    // Only the command ignores case: a password does not.
    words[0] = words[0].ToLowerInvariant();
    switch (words) {
      case ["quit"]:
        return false;
      case ["login", var name, var password]:
        client.Login(name, password);
        break;
      case ["who"]:
        client.AskWho();
        break;
      case ["logout"]:
        client.Logout();
        break;
      default:
        write(HELP);
        break;
    }

    return true;
  }
}
