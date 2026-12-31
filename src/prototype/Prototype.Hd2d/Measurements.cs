// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.Graphics;

namespace Prototype.Hd2d;

/// <summary>What the frames of the benchmark cost.</summary>
public sealed class Measurements {
  private readonly static string[] _names = ["preparation", "frame"];

  // They have a place for every frame, so that the measure takes no memory of its own.
  private readonly List<double>[] _samples = [.. _names.Select(_ => new List<double>(200_000))];
  private long _alive;
  private long _allocated;
  private RenderStatistics _last;
  private long _sent;

  /// <summary>Number of frames measured.</summary>
  public int Count => _samples[0].Count;

  /// <summary>Records a frame.</summary>
  public void Add(in FrameSample sample) {
    _samples[0].Add(sample.Preparation.TotalMilliseconds);
    _samples[1].Add(sample.Frame.TotalMilliseconds);
    _alive += sample.Alive;
    _allocated += sample.Allocated;
    _sent += sample.Statistics.BytesSent;
    _last = sample.Statistics;
  }

  /// <summary>Returns a summary to show in the terminal, which <c>eng/measure.py</c> reads.</summary>
  public override string ToString() {
    if (Count == 0) { throw new InvalidOperationException("No frames were measured."); }

    var lines = new List<string> {
      Format(
        $"frames={Count} particles={(double)_alive / Count:F0} allocated={(double)_allocated / Count:F1} sent={(double)_sent / Count:F0} (bytes per frame)"),
      Format(
        $"draws: meshes={_last.MeshDraws} billboards={_last.BillboardDraws} effects={_last.EffectDraws} overlay={_last.OverlayDraws}")
    };
    for (var index = 0; index < _names.Length; index++) {
      var sorted = _samples[index].Order().ToArray();
      lines.Add(Format(
        $"{_names[index],-11} p50={At(sorted, 0.5):F3} p95={At(sorted, 0.95):F3} p99={At(sorted, 0.99):F3} (ms)"));
    }

    return string.Join(Environment.NewLine, lines);
  }

  /// <summary>Returns the nearest-rank percentile of values in order.</summary>
  private static double At(double[] sorted, double fraction)
    => sorted[Math.Clamp((int)Math.Ceiling(fraction * sorted.Length) - 1, 0, sorted.Length - 1)];

  private static string Format(FormattableString line)
    => line.ToString(CultureInfo.InvariantCulture);
}
