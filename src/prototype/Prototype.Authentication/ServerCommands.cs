// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;

namespace Prototype.Authentication;

/// <summary>What the person who runs the server may write.</summary>
/// <param name="server">Receives the commands.</param>
/// <param name="save">Saves the accounts after they change.</param>
/// <param name="write">Receives the answers.</param>
public sealed class ServerCommands(AuthenticationServer server, Action save, Action<string> write) {
  /// <summary>Every command, to show to a person.</summary>
  public const string HELP = "Commands: add NAME PASSWORD, remove NAME, list, kick NAME, revoke NAME, stop.";

  /// <summary>Runs a line, and returns false when the program should end.</summary>
  public bool Run(string line) {
    ArgumentNullException.ThrowIfNull(line);
    var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (words.Length == 0) { return true; }

    // Only the command ignores case: a password does not.
    words[0] = words[0].ToLowerInvariant();
    switch (words) {
      case ["stop"]:
        return false;
      case ["add", var name, var password]:
        Add(name, password);
        break;
      case ["remove", var name]:
        Remove(name);
        break;
      case ["list"]:
        List();
        break;
      case ["kick", var name]:
        if (!server.Kick(name)) { write($"Nobody is in as {name}."); }

        break;
      case ["revoke", var name]:
        if (!server.Revoke(name)) { write($"{name} has no session."); }

        break;
      default:
        write(HELP);
        break;
    }

    return true;
  }

  private void Add(string name, string password) {
    if (!Accounts.IsName(name)) {
      write(string.Create(CultureInfo.InvariantCulture,
        $"A name has 1 to {Accounts.LONGEST_NAME} letters or digits."));
    }
    else if (!Accounts.IsPassword(password)) {
      write(string.Create(CultureInfo.InvariantCulture,
        $"A password has {Accounts.SHORTEST_PASSWORD} to {Accounts.LONGEST_PASSWORD} characters, without spaces."));
    }
    else if (!server.Accounts.Add(name, password)) { write($"There is already an account called {name}."); }
    else {
      Save();
      write($"Added {name}.");
    }
  }

  private void Remove(string name) {
    if (!server.Remove(name)) {
      write($"There is no account called {name}.");
      return;
    }

    Save();
    write($"Removed {name}.");
  }

  private void List() {
    var names = server.Accounts.All.Select(account => account.Name).ToArray();
    var signedIn = server.SignedIn;
    write(names.Length == 0
      ? "There are no accounts."
      : $"Accounts: {string.Join(", ", names)}. In now: {(signedIn.Count == 0 ? "nobody" : string.Join(", ", signedIn))}.");
  }

  /// <summary>A file that cannot be written does not stop the server, which keeps what is in memory.</summary>
  private void Save() {
    try { save(); }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException) {
      write($"Could not save the accounts: {error.Message}");
    }
  }
}
