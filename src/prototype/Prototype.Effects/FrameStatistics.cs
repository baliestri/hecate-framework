// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.Graphics;

namespace Prototype.Effects;

/// <summary>Time between frames, and what the renderer did in the last one.</summary>
public sealed class FrameStatistics {
  private readonly List<TimeSpan> _samples = new(200_000);

  /// <summary>Number of frames measured.</summary>
  public int Count => _samples.Count;

  /// <summary>What the renderer did in the last frame.</summary>
  public RenderStatistics Last { get; set; }

  /// <summary>Records the time between two frames.</summary>
  public void Add(TimeSpan sample)
    => _samples.Add(sample);

  /// <summary>Returns the percentiles 50, 95, and 99 in milliseconds, by the nearest rank.</summary>
  public (double Half, double Most, double Almost) GetPercentiles() {
    if (_samples.Count == 0) { throw new InvalidOperationException("No frames were measured."); }

    var sorted = _samples.Order().ToArray();
    return (At(0.5), At(0.95), At(0.99));

    double At(double fraction) {
      return sorted[(int)Math.Ceiling(fraction * sorted.Length) - 1].TotalMilliseconds;
    }
  }

  /// <summary>Returns a summary to show in the terminal.</summary>
  public override string ToString() {
    var (half, most, almost) = GetPercentiles();
    return string.Create(CultureInfo.InvariantCulture,
      $"frames={Count} p50={half:F3} p95={most:F3} p99={almost:F3} (ms) draws: meshes={Last.MeshDraws} billboards={Last.BillboardDraws} effects={Last.EffectDraws}");
  }
}
