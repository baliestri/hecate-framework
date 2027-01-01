// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class LiquidTurnsTests {
  private const double PERIOD = 64;

  public static TheoryData<int> All => [.. Enumerable.Range(0, LiquidTurns.COUNT)];

  internal static Vector2 Get(in LiquidTurns turns, int index) {
    var pair = turns[index / 2];
    return index % 2 == 0 ? new Vector2(pair.X, pair.Y) : new Vector2(pair.Z, pair.W);
  }

  /// <summary>Otherwise the liquid would jump every time that the pattern starts again.</summary>
  [Theory]
  [MemberData(nameof(All))]
  public void EndWhereTheyStarted(int index) {
    AssertClose(Get(LiquidTurns.Create(0), index), Get(LiquidTurns.Create(PERIOD), index));
    AssertClose(Get(LiquidTurns.Create(0.01), index), Get(LiquidTurns.Create(PERIOD + 0.01), index));
    AssertClose(Get(LiquidTurns.Create(-0.01), index), Get(LiquidTurns.Create(PERIOD - 0.01), index));
  }

  /// <summary>Two weeks later, a float would only have steps of an eighth of a second.</summary>
  [Theory]
  [MemberData(nameof(All))]
  public void AreTheSameAfterManyPeriods(int index) {
    foreach (var seconds in (double[])[3, 3.125, 40.0625])
      Assert.Equal(Get(LiquidTurns.Create(seconds), index), Get(LiquidTurns.Create(seconds + 20_000 * PERIOD), index));
  }

  /// <summary>None of them stops, and none is so fast that it cannot be followed.</summary>
  [Theory]
  [MemberData(nameof(All))]
  public void TurnAtTheirOwnSpeed(int index) {
    var turn = Get(LiquidTurns.Create(0.25), index);
    Assert.Equal(1, turn.Length(), 0.0001f);
    var angle = GetAngle(turn) - GetAngle(Get(LiquidTurns.Create(0), index));
    Assert.InRange(angle, 0.2f, 1);
    Assert.Equal((14 + index) * 0.25f * MathF.Tau / 64, angle, 0.0001f);
  }

  /// <summary>The shader mirrors them into the rest of the circle. In the same place, the pattern would be a grid.</summary>
  [Fact]
  public void StartSpreadOverAnEighthOfTheCircle() {
    var turns = LiquidTurns.Create(0);
    float[] angles = [.. Enumerable.Range(0, LiquidTurns.COUNT).Select(index => GetAngle(Get(turns, index))).Order()];
    Assert.All(angles, (angle, place) => Assert.Equal((place + 0.5f) * MathF.Tau / 8 / 16, angle, 0.0001f));
  }

  private static float GetAngle(Vector2 turn)
    => MathF.Atan2(turn.Y, turn.X);

  private static void AssertClose(Vector2 expected, Vector2 actual)
    => Assert.InRange(Vector2.Distance(expected, actual), 0, 0.00001f);
}
