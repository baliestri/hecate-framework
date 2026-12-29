// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Globalization;
using System.Numerics;
using Sylphie.Graphics;
using Sylphie.UI;

namespace Prototype.Effects;

/// <summary>Resolutions of the showcase, and the text that explains the one in use.</summary>
public static class ResolutionPanel {
  private const float MARGIN = 24; // In pixels, as the others.
  private const float PADDING = 14;
  private const float RADIUS = 10;

  private readonly static Vector4 _background = new(0.1f, 0.12f, 0.17f, 1);
  private readonly static Vector4 _text = new(0.95f, 0.96f, 0.97f, 1);

  private readonly static SceneResolution[] _choices = [
    SceneResolution.Window, SceneResolution.FromScale(0.75f), SceneResolution.FromScale(0.5f),
    SceneResolution.FromHeight(360, ImageFilter.Nearest)
  ];

  /// <summary>Returns the resolution after another one, or the window after one that is not of the showcase.</summary>
  public static SceneResolution GetNext(SceneResolution current)
    => _choices[(Array.IndexOf(_choices, current) + 1) % _choices.Length];

  /// <summary>Returns the text about a resolution, or nothing for the size of the window.</summary>
  /// <param name="resolution">What was asked for.</param>
  /// <param name="width">Width of the window, in pixels.</param>
  /// <param name="height">Height of the window, in pixels.</param>
  public static IReadOnlyList<string> Describe(SceneResolution resolution, int width, int height) {
    if (resolution == SceneResolution.Window) { return []; }

    var (sceneWidth, sceneHeight) = resolution.GetSize(width, height);
    var asked = resolution.Height is { } fixedHeight
      ? Format($"height of {fixedHeight}")
      : Format($"{resolution.Scale * 100:0.#}% of the window");
    var change = sceneHeight == height
      ? "the same size"
      : Format($"{height / (double)sceneHeight:0.##} times as large");
    return [
      Format($"Scene: {sceneWidth} × {sceneHeight}"), Format($"Window: {width} × {height}, {change}"),
      $"Asked for: {asked}, {(resolution.Filter is ImageFilter.Nearest ? "nearest" : "linear")}"
    ];

    static string Format(FormattableString text) {
      return text.ToString(CultureInfo.InvariantCulture);
    }
  }

  /// <summary>Draws the text at the bottom left, as sharp as the window, whatever the resolution.</summary>
  public static void Draw(Canvas canvas, SceneResolution resolution) {
    ArgumentNullException.ThrowIfNull(canvas);
    var lines = Describe(resolution, (int)canvas.Size.X, (int)canvas.Size.Y);
    if (lines.Count == 0) { return; }

    var font = canvas.Font;
    var size = new Vector2(lines.Max(line => font.Measure(line)), lines.Count * font.LineHeight) +
               new Vector2(PADDING * 2);
    var corner = new Vector2(MARGIN, canvas.Size.Y - MARGIN - size.Y);
    canvas.Fill(new RectangleF(corner.X, corner.Y, size.X, size.Y), _background, RADIUS);
    for (var index = 0; index < lines.Count; index++)
      canvas.Write(lines[index], corner + new Vector2(PADDING, PADDING + index * font.LineHeight), _text);
  }
}
