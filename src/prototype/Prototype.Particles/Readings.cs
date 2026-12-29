// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Globalization;
using Sylphie.Core;

namespace Prototype.Particles;

/// <summary>
///   What the panel shows about the last frames: averages of a quarter of a second, whose texts only change when the
///   number in them does.
/// </summary>
public sealed class Readings {
  private const double PERIOD_SECONDS = 0.25;

  private readonly Reading _alive = new(1, static value => Format($"{value:N0}"));
  private readonly Reading _allocated = new(1, FormatBytes);
  private readonly Reading _draws = new(1, static value => Format($"{value:N0}"));
  private readonly Reading _preparation = new(0.01, FormatTime);
  private readonly Reading _simulation = new(0.01, FormatTime);
  private readonly Reading _sorting = new(0.01, FormatTime);
  private readonly Reading _totalAllocated = new(1, FormatBytes);
  private int _count;
  private double _seconds;

  /// <summary>Particles alive.</summary>
  public Signal<string> Alive => _alive.Text;

  /// <summary>Draws of billboards.</summary>
  public Signal<string> Draws => _draws.Text;

  /// <summary>Time to update the emitters.</summary>
  public Signal<string> Simulation => _simulation.Text;

  /// <summary>Time to order what is transparent.</summary>
  public Signal<string> Sorting => _sorting.Text;

  /// <summary>Time to prepare the whole frame on the CPU, without the wait for the screen or for the GPU.</summary>
  public Signal<string> Preparation => _preparation.Text;

  /// <summary>Memory that the emitters, the scene, and the renderer take in a frame.</summary>
  public Signal<string> Allocated => _allocated.Text;

  /// <summary>Memory that the whole frame takes, with the input and the panel.</summary>
  public Signal<string> TotalAllocated => _totalAllocated.Text;

  /// <summary>Records a frame.</summary>
  public void Add(in FrameSample sample) {
    _alive.Add(sample.Alive);
    _draws.Add(sample.Statistics.BillboardDraws);
    _simulation.Add(sample.Simulation.TotalMilliseconds);
    _sorting.Add(sample.Statistics.Ordering.TotalMilliseconds);
    _preparation.Add(sample.Statistics.Recording.TotalMilliseconds);
    _allocated.Add(sample.Allocated);
    _totalAllocated.Add(sample.TotalAllocated);
    _count++;
    _seconds += sample.Frame.TotalSeconds;
    if (_seconds < PERIOD_SECONDS) { return; }

    ReadOnlySpan<Reading> readings = [
      _alive, _draws, _simulation, _sorting, _preparation, _allocated, _totalAllocated
    ];
    foreach (var reading in readings) reading.Show(_count);

    (_count, _seconds) = (0, 0);
  }

  private static string FormatTime(double milliseconds)
    => Format($"{milliseconds:F2} ms");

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
