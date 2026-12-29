// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Security.Cryptography;

namespace Prototype.Authentication;

/// <summary>The accounts of a server. Names do not care about case.</summary>
/// <param name="iterations">How many times the hash of a new password repeats.</param>
/// <param name="saved">Accounts that already exist.</param>
public sealed class Accounts(int iterations = Accounts.DEFAULT_ITERATIONS, IEnumerable<Account>? saved = null) {
  /// <summary>Iterations of a new password when no other number is given.</summary>
  private const int DEFAULT_ITERATIONS = 600_000;

  /// <summary>Longest name.</summary>
  public const int LONGEST_NAME = 16;

  /// <summary>Shortest password.</summary>
  public const int SHORTEST_PASSWORD = 8;

  /// <summary>Longest password.</summary>
  public const int LONGEST_PASSWORD = 128;

  private readonly Dictionary<string, Account> _accounts =
    (saved ?? []).ToDictionary(account => account.Name, StringComparer.OrdinalIgnoreCase);

  // Checking a password against it costs what an account costs, and never succeeds.
  private readonly Account _decoy = new("", RandomNumberGenerator.GetBytes(Account.SALT_SIZE),
    RandomNumberGenerator.GetBytes(Account.HASH_SIZE), iterations);

  /// <summary>Every account, by name.</summary>
  public IReadOnlyList<Account> All
    => [.. _accounts.Values.OrderBy(account => account.Name, StringComparer.OrdinalIgnoreCase)];

  /// <summary>Tells whether a text may be the name of an account: letters and digits of ASCII.</summary>
  public static bool IsName(string name) {
    ArgumentNullException.ThrowIfNull(name);
    return name.Length is >= 1 and <= LONGEST_NAME && name.All(char.IsAsciiLetterOrDigit);
  }

  /// <summary>Tells whether a text may be a password: not too short or long, and without spaces.</summary>
  public static bool IsPassword(string password) {
    ArgumentNullException.ThrowIfNull(password);
    return password.Length is >= SHORTEST_PASSWORD and <= LONGEST_PASSWORD && !password.Any(char.IsWhiteSpace);
  }

  /// <summary>Creates an account.</summary>
  /// <returns>False when there is already one with this name.</returns>
  /// <exception cref="ArgumentException">The name or the password is not acceptable.</exception>
  public bool Add(string name, string password) {
    if (!IsName(name)) { throw new ArgumentException("Not a name.", nameof(name)); }

    if (!IsPassword(password)) { throw new ArgumentException("Not a password.", nameof(password)); }

    if (_accounts.ContainsKey(name)) { return false; }

    _accounts.Add(name, Account.Create(name, password, iterations));
    return true;
  }

  /// <summary>Removes an account.</summary>
  /// <returns>False when there is none with this name.</returns>
  public bool Remove(string name)
    => _accounts.Remove(name);

  /// <summary>Returns the account of a name, or null.</summary>
  public Account? Find(string name)
    => _accounts.GetValueOrDefault(name);

  /// <summary>
  ///   Returns the account of a name, or one that no password matches. Who checks it does not tell, by the time that it
  ///   takes, whether the name exists.
  /// </summary>
  public Account FindOrDecoy(string name)
    => Find(name) ?? _decoy;
}
