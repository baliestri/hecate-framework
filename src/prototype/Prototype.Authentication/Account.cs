// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Security.Cryptography;

namespace Prototype.Authentication;

/// <summary>An account as the server keeps it. It knows how to check a password, and not which one it is.</summary>
/// <param name="name">Name, as it was written when the account was created.</param>
/// <param name="salt">Random bytes that make equal passwords have different hashes.</param>
/// <param name="hash">PBKDF2 of the password with SHA-256.</param>
/// <param name="iterations">How many times the hash repeats, which makes guessing slow.</param>
public sealed class Account(string name, byte[] salt, byte[] hash, int iterations) {
  /// <summary>Size of a salt.</summary>
  public const int SALT_SIZE = 16;

  /// <summary>Size of a hash.</summary>
  public const int HASH_SIZE = 32;

  /// <summary>Name, as it was written when the account was created.</summary>
  public string Name { get; } = name;

  /// <summary>Random bytes of this account.</summary>
  public byte[] Salt { get; } = salt;

  /// <summary>Hash of the password.</summary>
  public byte[] Hash { get; } = hash;

  /// <summary>How many times the hash repeats.</summary>
  public int Iterations { get; } = iterations;

  /// <summary>Creates an account with a new salt.</summary>
  public static Account Create(string name, string password, int iterations) {
    var salt = RandomNumberGenerator.GetBytes(SALT_SIZE);
    return new Account(name, salt, Derive(password, salt, iterations), iterations);
  }

  /// <summary>Tells whether this is the password. It is slow on purpose, and may run in any thread.</summary>
  public bool Matches(string password)
    => CryptographicOperations.FixedTimeEquals(Derive(password, Salt, Iterations), Hash);

  private static byte[] Derive(string password, byte[] salt, int iterations)
    => Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, HASH_SIZE);
}
