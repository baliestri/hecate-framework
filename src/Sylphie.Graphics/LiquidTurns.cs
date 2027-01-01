// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using System.Runtime.CompilerServices;

namespace Sylphie.Graphics;

/// <summary>
///   How far the corners of the pattern of the liquids have turned, as the cosine and the sine of two of them in each
///   vector.
/// </summary>
[InlineArray(COUNT / 2)]
internal struct LiquidTurns {
  /// <summary>How many there are. Each one is faster than the one before.</summary>
  internal const int COUNT = 16;

  private Vector4 _first;

  /// <summary>Seconds after which the pattern starts again.</summary>
  private const double PERIOD = 64;

  /// <summary>How many times the slowest one turns in a period. All of them turn a whole number of times.</summary>
  private const int SLOWEST = 14;

  internal static LiquidTurns Create(double seconds) {
    // The digits that a float does not have are lost here, where they are of whole periods.
    var part = Math.IEEERemainder(seconds, PERIOD) / PERIOD;
    var turns = new LiquidTurns();
    for (var pair = 0; pair < COUNT / 2; pair++) {
      var (firstSine, firstCosine) = Math.SinCos(GetAngle(part, pair * 2));
      var (secondSine, secondCosine) = Math.SinCos(GetAngle(part, pair * 2 + 1));
      turns[pair] = new Vector4((float)firstCosine, (float)firstSine, (float)secondCosine, (float)secondSine);
    }

    return turns;
  }

  /// <summary>
  ///   Returns the angle of one. They start spread over an eighth of a turn, which the shader mirrors into the others, or
  ///   the pattern would have only four directions when the time is zero.
  /// </summary>
  private static double GetAngle(double part, int index)
    => Math.Tau * (part * (SLOWEST + index) + (index * 7 % COUNT + 0.5) / COUNT / 8);
}
