// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

namespace Prototype.Authentication;

/// <summary>Counts the attempts of each name, and blocks who guesses. The time comes from who asks.</summary>
public sealed class Attempts {
  /// <summary>Attempts that a name has before the block.</summary>
  public const int LIMIT = 5;

  /// <summary>How long a block lasts, and how long a name without attempts is remembered.</summary>
  public readonly static TimeSpan Block = TimeSpan.FromSeconds(30);

  private readonly Dictionary<string, (int Count, TimeSpan Last)> _names = new(StringComparer.OrdinalIgnoreCase);

  /// <summary>
  ///   Counts an attempt before the password is checked, so attempts that run at the same time do not pass the limit.
  /// </summary>
  /// <returns>False when the name is blocked. A refusal does not count.</returns>
  public bool TryStart(string name, TimeSpan now) {
    // Without this, who tries random names would fill the memory.
    foreach (var (other, (_, last)) in _names)
      if (now - last >= Block) { _names.Remove(other); }

    var count = _names.GetValueOrDefault(name).Count;
    if (count >= LIMIT) { return false; }

    _names[name] = (count + 1, now);
    return true;
  }

  /// <summary>Forgets the attempts of a name whose password was right.</summary>
  public void Succeed(string name)
    => _names.Remove(name);
}
