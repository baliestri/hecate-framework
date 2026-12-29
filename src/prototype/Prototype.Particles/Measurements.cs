// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.Graphics;

namespace Prototype.Particles;

/// <summary>What the benchmark collects from each frame, with every part of the work by itself.</summary>
public sealed class Measurements {
  private readonly static string[] _names = ["simulation", "extraction", "ordering", "recording", "frame"];
  private readonly List<double>[] _samples = [.. _names.Select(_ => new List<double>(200_000))];
  private long _alive;
  private long _allocated;
  private RenderStatistics _last;

  /// <summary>Number of frames measured.</summary>
  public int Count => _samples[0].Count;

  /// <summary>Records a frame.</summary>
  /// <param name="simulation">Time to update the emitters.</param>
  /// <param name="extraction">Time to copy the particles to the frame.</param>
  /// <param name="frame">Time since the frame before this one.</param>
  /// <param name="allocated">Managed memory taken by all of it, in bytes.</param>
  /// <param name="alive">Particles alive.</param>
  /// <param name="statistics">What the renderer did.</param>
  public void Add(TimeSpan simulation, TimeSpan extraction, TimeSpan frame, long allocated, int alive,
    in RenderStatistics statistics) {
    ReadOnlySpan<TimeSpan> times = [simulation, extraction, statistics.Ordering, statistics.Recording, frame];
    for (var index = 0; index < times.Length; index++) _samples[index].Add(times[index].TotalMilliseconds);

    _allocated += allocated;
    _alive += alive;
    _last = statistics;
  }

  /// <summary>Returns a summary to show in the terminal.</summary>
  public override string ToString() {
    if (Count == 0) { throw new InvalidOperationException("No frames were measured."); }

    var lines = new List<string> {
      Format($"frames={Count} alive={_alive / Count} allocated={(double)_allocated / Count:F1} (bytes per frame)"),
      Format($"draws: meshes={_last.MeshDraws} billboards={_last.BillboardDraws} effects={_last.EffectDraws}"),
      Format($"changes: pipelines={_last.PipelineChanges} images={_last.ImageChanges} sent={_last.BytesSent} (bytes)")
    };
    for (var index = 0; index < _names.Length; index++) {
      var sorted = _samples[index].Order().ToArray();
      lines.Add(Format(
        $"{_names[index],-10} p50={At(sorted, 0.5):F3} p95={At(sorted, 0.95):F3} p99={At(sorted, 0.99):F3} (ms)"));
    }

    return string.Join(Environment.NewLine, lines);
  }

  /// <summary>Returns the nearest-rank percentile, with <paramref name="fraction" /> from 0 to 1.</summary>
  private static double At(double[] sorted, double fraction)
    => sorted[Math.Clamp((int)Math.Ceiling(fraction * sorted.Length) - 1, 0, sorted.Length - 1)];

  private static string Format(FormattableString line)
    => line.ToString(CultureInfo.InvariantCulture);
}
