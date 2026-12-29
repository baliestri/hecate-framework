// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;

namespace Prototype.Lighting;

/// <summary>Times between frames, collected by the benchmark.</summary>
public sealed class FrameStatistics {
  private readonly List<TimeSpan> _samples = new(100_000);

  /// <summary>Number of frames measured.</summary>
  public int Count => _samples.Count;

  /// <summary>Records the time between two frames.</summary>
  public void Add(TimeSpan sample)
    => _samples.Add(sample);

  /// <summary>Returns a summary to show in the terminal.</summary>
  public override string ToString()
    => string.Create(CultureInfo.InvariantCulture,
      $"frames={Count} p50={GetPercentile(0.5).TotalMilliseconds:F2} p95={GetPercentile(0.95).TotalMilliseconds:F2} p99={GetPercentile(0.99).TotalMilliseconds:F2} (ms)");

  /// <summary>Returns the nearest-rank percentile, with <paramref name="fraction" /> from 0 to 1.</summary>
  public TimeSpan GetPercentile(double fraction) {
    if (_samples.Count == 0) { throw new InvalidOperationException("No frames were measured."); }

    var sorted = _samples.Order().ToArray();
    return sorted[Math.Clamp((int)Math.Ceiling(fraction * sorted.Length) - 1, 0, sorted.Length - 1)];
  }
}
