// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;
using Sylphie.Core;

namespace Prototype.Effects;

/// <summary>Makes color tables in code. Neither of them can be made with the four values of the color grading.</summary>
public static class Looks {
  /// <summary>Blue shadows under orange lights.</summary>
  public const string DUSK = "dusk";

  /// <summary>An old photograph, with a black that is gray and greens that are almost gone.</summary>
  public const string FADED = "faded";

  private const int SIZE = 33;
  private readonly static Vector3 _luminance = new(0.2126f, 0.7152f, 0.0722f);

  /// <summary>Names of the tables, in the order in which the showcase goes through them.</summary>
  public static IReadOnlyList<string> Names { get; } = [DUSK, FADED];

  /// <summary>Returns one of the tables.</summary>
  /// <exception cref="ArgumentOutOfRangeException">There is no table with this name.</exception>
  public static ColorTableData Create(string name)
    => name switch {
      DUSK => Fill(MakeDusk),
      FADED => Fill(Fade),
      var _ => throw new ArgumentOutOfRangeException(nameof(name), name, "There is no such table.")
    };

  /// <summary>Asks for the new color of each one, from 0 to 1 as on the screen, with red changing first.</summary>
  private static ColorTableData Fill(Func<Vector3, Vector3> change) {
    var values = new float[SIZE * SIZE * SIZE * 3];
    for (var index = 0; index < values.Length / 3; index++) {
      var (red, green, blue) = (index % SIZE, index / SIZE % SIZE, index / (SIZE * SIZE));
      var color = new Vector3(red, green, blue) / (SIZE - 1);
      Vector3.Clamp(change(color), Vector3.Zero, Vector3.One).CopyTo(values.AsSpan(index * 3));
    }

    return new ColorTableData(SIZE, values);
  }

  private static Vector3 MakeDusk(Vector3 color) {
    // Mostly multiplied, so that what is dark keeps its differences.
    var shadow = color * new Vector3(0.75f, 0.88f, 1.1f) + new Vector3(0.02f, 0.03f, 0.12f);
    var lit = color * new Vector3(1.06f, 0.95f, 0.8f) + new Vector3(0.03f, 0, 0);
    return Vector3.Lerp(shadow, lit, Easing.SmoothStep(0, 1, Vector3.Dot(color, _luminance)));
  }

  private static Vector3 Fade(Vector3 color) {
    var green = MathF.Max(0, color.Y - MathF.Max(color.X, color.Z));
    var gray = new Vector3(Vector3.Dot(color, _luminance));
    var muted = Vector3.Lerp(color, gray, Math.Clamp(0.2f + green * 3, 0, 0.85f));
    return new Vector3(0.16f, 0.14f, 0.15f) + muted * new Vector3(0.8f, 0.78f, 0.72f);
  }
}
