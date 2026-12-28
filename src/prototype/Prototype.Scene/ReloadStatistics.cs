// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics;
using System.Globalization;

namespace Prototype.Scene;

/// <summary>Goes from scene to scene, and shows the memory along the way.</summary>
/// <param name="total">How many times to change the scene.</param>
public sealed class ReloadStatistics(int total) {
  private const int LINES = 10;

  private int _count;

  /// <summary>Counts a scene that was shown. Returns false when it was the last one.</summary>
  public bool Count(TextWriter output) {
    ArgumentNullException.ThrowIfNull(output);
    _count++;
    if (_count == 1 ||
        _count == total ||
        _count % Math.Max(total / LINES, 1) == 0) { output.WriteLine(Describe()); }

    return _count < total;
  }

  private string Describe() {
    const double MEGABYTE = 1024 * 1024;
    using var process = Process.GetCurrentProcess();
    var managed = GC.GetTotalMemory(true) / MEGABYTE;
    var all = process.PrivateMemorySize64 / MEGABYTE;
    return string.Create(CultureInfo.InvariantCulture,
      $"scenes={_count} managed={managed:F1} process={all:F1} (MB)");
  }
}
