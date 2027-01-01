// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;

namespace Prototype.Liquids;

/// <summary>Times between frames, and the memory that each one took, collected by the benchmark.</summary>
public sealed class FrameStatistics {
  private readonly List<TimeSpan> _samples = new(200_000);
  private long _allocated;

  /// <summary>Records a frame.</summary>
  /// <param name="time">Time between this frame and the previous one.</param>
  /// <param name="allocated">Managed memory that the scene and the renderer took, in bytes.</param>
  public void Add(TimeSpan time, long allocated) {
    _samples.Add(time);
    _allocated += allocated;
  }

  /// <summary>Returns a summary to show in the terminal.</summary>
  public override string ToString()
    => string.Create(CultureInfo.InvariantCulture,
      $"frames={_samples.Count} p50={GetPercentile(0.5).TotalMilliseconds:F3} p95={GetPercentile(0.95).TotalMilliseconds:F3} p99={GetPercentile(0.99).TotalMilliseconds:F3} (ms) allocated={_allocated / _samples.Count} (bytes per frame)");

  /// <summary>Returns the nearest-rank percentile, with <paramref name="fraction" /> from 0 to 1.</summary>
  public TimeSpan GetPercentile(double fraction) {
    if (_samples.Count == 0) { throw new InvalidOperationException("No frames were measured."); }

    var sorted = _samples.Order().ToArray();
    return sorted[Math.Clamp((int)Math.Ceiling(fraction * sorted.Length) - 1, 0, sorted.Length - 1)];
  }
}
