// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.Core;

namespace Prototype.Hd2d;

/// <summary>
///   What the panel shows about the last frames: averages of a quarter of a second, whose texts only change when the
///   number in them does.
/// </summary>
public sealed class Readings {
  private const double PERIOD_SECONDS = 0.25;

  private readonly Reading _alive = new(1, static value => Format($"{value:N0}"));
  private readonly Reading _allocated = new(1, FormatBytes);
  private readonly Reading _draws = new(1, static value => Format($"{value:N0}"));
  private readonly Reading _frame = new(0.1, static value => Format($"{value:F1} ms"));
  private readonly Reading _preparation = new(0.01, static value => Format($"{value:F2} ms"));
  private int _count;
  private double _seconds;

  /// <summary>Time from a frame to the next one.</summary>
  public Signal<string> Frame => _frame.Text;

  /// <summary>Time to prepare a frame on the CPU.</summary>
  public Signal<string> Preparation => _preparation.Text;

  /// <summary>Draws of models, of billboards, and of the panel.</summary>
  public Signal<string> Draws => _draws.Text;

  /// <summary>Particles alive.</summary>
  public Signal<string> Alive => _alive.Text;

  /// <summary>Memory that a frame takes, with the panel.</summary>
  public Signal<string> Allocated => _allocated.Text;

  /// <summary>Records a frame.</summary>
  public void Add(in FrameSample sample) {
    var statistics = sample.Statistics;
    _frame.Add(sample.Frame.TotalMilliseconds);
    _preparation.Add(sample.Preparation.TotalMilliseconds);
    _draws.Add(statistics.MeshDraws + statistics.BillboardDraws + statistics.OverlayDraws);
    _alive.Add(sample.Alive);
    _allocated.Add(sample.Allocated);
    _count++;
    _seconds += sample.Frame.TotalSeconds;
    if (_seconds < PERIOD_SECONDS) { return; }

    ReadOnlySpan<Reading> readings = [_frame, _preparation, _draws, _alive, _allocated];
    foreach (var reading in readings) reading.Show(_count);

    (_count, _seconds) = (0, 0);
  }

  /// <summary>Never says zero when something was allocated, however rare it is.</summary>
  private static string FormatBytes(double bytes)
    => bytes switch {
      0 => "0 B/frame",
      < 1 => "under 1 B/frame",
      < 1000 => Format($"{bytes:F0} B/frame"),
      var _ => Format($"{bytes / 1000:F1} kB/frame")
    };

  private static string Format(FormattableString text)
    => text.ToString(CultureInfo.InvariantCulture);

  /// <summary>One value, with the smallest change that its text shows.</summary>
  private sealed class Reading(double step, Func<double, string> format) {
    private double? _shown;
    private double _sum;

    /// <summary>What to show, which is a dash until the first average.</summary>
    public Signal<string> Text { get; } = new("-");

    public void Add(double value)
      => _sum += value;

    /// <summary>Shows the average of what was added, and starts another one.</summary>
    public void Show(int count) {
      var average = _sum / count;
      _sum = 0;
      // What is too small to be shown still is not zero.
      var rounded = average > 0 ? Math.Max(Math.Round(average / step) * step, step / 2) : 0;
      if (_shown is { } shown &&
          rounded.Equals(shown)) { return; }

      _shown = rounded;
      Text.Value = format(rounded);
    }
  }
}
