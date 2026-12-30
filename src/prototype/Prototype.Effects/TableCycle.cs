// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.Graphics;

namespace Prototype.Effects;

/// <summary>Goes from one color table to the next one, little by little, and then to none.</summary>
public sealed class TableCycle {
  /// <summary>Seconds from one table to the next one.</summary>
  public const float SECONDS = 2;

  private const int NONE = -1;
  private readonly IReadOnlyList<(string Name, ColorTableId Table)> _tables;
  private int _from = NONE;
  private bool _isMoving;
  private float _progress = 1;
  private int _to = NONE;

  /// <summary>Starts without a table, or with what was asked for.</summary>
  /// <param name="tables">Every table, in order, with its name.</param>
  /// <param name="start">Tables to start with, or null. They stay as they are until the next change.</param>
  /// <exception cref="ArgumentException">One of the names is not in the list.</exception>
  public TableCycle(IReadOnlyList<(string Name, ColorTableId Table)> tables, TableChoice? start = null) {
    ArgumentNullException.ThrowIfNull(tables);
    _tables = tables;
    if (start is not { } choice) { return; }

    _to = Find(choice.First);
    if (choice.Second is { } second) { (_from, _to, _progress) = (_to, Find(second), choice.Blend); }

    int Find(string name) {
      for (var index = 0; index < tables.Count; index++)
        if (string.Equals(tables[index].Name, name, StringComparison.Ordinal)) { return index; }

      throw new ArgumentException($"There is no table '{name}'.", nameof(start));
    }
  }

  /// <summary>Starts to go to the next table. It does nothing while the change before it goes on.</summary>
  public void Advance() {
    if (_isMoving) { return; }

    // A mix of the command line first goes to its end.
    if (_progress >= 1) { (_from, _to, _progress) = (_to, _to + 1 < _tables.Count ? _to + 1 : NONE, 0); }

    _isMoving = true;
  }

  /// <summary>Goes on with the change.</summary>
  public void Update(float seconds) {
    if (!_isMoving) { return; }

    _progress = MathF.Min(_progress + seconds / SECONDS, 1);
    _isMoving = _progress < 1;
  }

  /// <summary>Returns what to give to the frame.</summary>
  /// <remarks>
  ///   Between a table and none, the amount changes. Between two tables, the amount stays, and the blend changes.
  /// </remarks>
  public ColorLookup GetLookup()
    => (_from, _to) switch {
      (NONE, NONE) => ColorLookup.Disabled,
      (NONE, var to) => new ColorLookup(_tables[to].Table, _progress),
      (var from, NONE) => new ColorLookup(_tables[from].Table, 1 - _progress),
      var (from, to) => new ColorLookup(_tables[from].Table) { Next = _tables[to].Table, Blend = _progress }
    };

  /// <summary>Returns the text about the tables in use, or nothing without one.</summary>
  public IReadOnlyList<string> Describe() {
    if (_progress >= 1) { return _to == NONE ? [] : [$"Colors: {GetName(_to)}"]; }

    var percent = (_progress * 100).ToString("0", CultureInfo.InvariantCulture);
    return [$"Colors: {GetName(_from)} to {GetName(_to)}, {percent}%"];
  }

  /// <summary>The path of a file does not fit on the screen.</summary>
  private string GetName(int table)
    => table == NONE ? "none" : Path.GetFileName(_tables[table].Name);
}
