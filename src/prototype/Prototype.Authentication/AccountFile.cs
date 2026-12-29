// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Text.Json;

namespace Prototype.Authentication;

/// <summary>Keeps the accounts in a JSON file, which has the hashes of the passwords and never the passwords.</summary>
public static class AccountFile {
  private const int VERSION = 1;

  /// <summary>A file that asks for more would freeze who checks the password.</summary>
  private const int MOST_ITERATIONS = 10_000_000;

  private readonly static JsonSerializerOptions _json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

  /// <summary>Returns the accounts of a file, which are none when there is no file.</summary>
  /// <exception cref="InvalidDataException">The file is there and is not of accounts.</exception>
  public static IReadOnlyList<Account> Load(string path) {
    if (!File.Exists(path)) { return []; }

    Document? document;
    try { document = JsonSerializer.Deserialize<Document>(File.ReadAllText(path), _json); }
    catch (JsonException error) { throw Invalid(path, error); }

    if (document is not { Version: VERSION, Accounts: { } entries }) { throw Invalid(path); }

    var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    var accounts = new List<Account>();
    foreach (var entry in entries) {
      if (entry is not { Name: { } name, Salt.Length: Account.SALT_SIZE, Hash.Length: Account.HASH_SIZE } ||
          entry.Iterations is < 1 or > MOST_ITERATIONS ||
          !Accounts.IsName(name) ||
          !names.Add(name)) { throw Invalid(path); }

      accounts.Add(new Account(name, entry.Salt, entry.Hash, entry.Iterations));
    }

    return accounts;
  }

  /// <summary>Writes the accounts, replacing the file only after all of it is written.</summary>
  public static void Save(string path, IEnumerable<Account> accounts) {
    ArgumentNullException.ThrowIfNull(accounts);
    var full = Path.GetFullPath(path);
    Directory.CreateDirectory(Path.GetDirectoryName(full)!);
    var entries = accounts.Select(account => new Entry(account.Name, account.Salt, account.Hash, account.Iterations));
    var written = full + ".tmp";
    File.WriteAllText(written, JsonSerializer.Serialize(new Document(VERSION, [.. entries]), _json));
    File.Move(written, full, true);
  }

  private static InvalidDataException Invalid(string path, Exception? error = null)
    => new($"{path} is not a file of accounts. Fix it or remove it.", error);

  private sealed record Document(int Version, IReadOnlyList<Entry?>? Accounts);

  private sealed record Entry(string? Name, byte[]? Salt, byte[]? Hash, int Iterations);
}
