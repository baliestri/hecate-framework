// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Particles;

namespace Sylphie.Tests.Particles;

public sealed class CurveTests {
  [Theory]
  [InlineData(0, 2)]
  [InlineData(0.2f, 2)]
  [InlineData(0.35f, 3)]
  [InlineData(0.5f, 4)]
  [InlineData(0.6f, 0)]
  [InlineData(1, 0)]
  public void ChangesEvenlyBetweenThePoints(float age, float expected)
    => Assert.Equal(expected, new Curve((0.2f, 2), (0.5f, 4), (0.6f, 0)).Evaluate(age), 5);

  [Fact]
  public void OnePointIsAConstant() {
    var curve = new Curve((0.7f, 3));
    foreach (var age in new[] { 0, 0.5f, 0.7f, 1 }) {
      Assert.Equal(3, curve.Evaluate(age));
      Assert.Equal(3 * age, curve.Integrate(age), 5);
      Assert.Equal(3 * age, new Curve(3).Integrate(age), 5);
    }
  }

  [Fact]
  public void AJumpHasTheLastValueAtItsAge() {
    var curve = new Curve((0, 0.5f), (0.5f, 0.5f), (0.5f, 9), (0.5f, 1), (1, 1));
    Assert.Equal(0.5f, curve.Evaluate(0.49999f), 4);
    Assert.Equal(1, curve.Evaluate(0.5f));
    Assert.Equal(0.25f, curve.Integrate(0.5f), 5);
    Assert.Equal(0.75f, curve.Integrate(1), 5);
  }

  [Fact]
  public void JumpsAtTheEnds() {
    var curve = new Curve((0, 5), (0, 1), (1, 1), (1, 7));
    Assert.Equal((1, 7), (curve.Evaluate(0), curve.Evaluate(1)));
    Assert.Equal(1, curve.Integrate(1), 5);
  }

  /// <summary>The distance is the area, and not the age multiplied by the speed of the moment.</summary>
  [Theory]
  [InlineData(0.1f)]
  [InlineData(0.3f)]
  [InlineData(0.55f)]
  [InlineData(0.8f)]
  [InlineData(1)]
  public void TheAreaIsTheOneOfASumOfSmallSteps(float age) {
    var curve = new Curve((0.1f, 1), (0.3f, 0.95f), (0.6f, 0.4f), (0.6f, 0.6f), (0.9f, -0.2f));
    const int STEPS = 100_000;
    var sum = 0.0;
    for (var step = 0; step < STEPS; step++) sum += curve.Evaluate((step + 0.5f) / STEPS * age) * (double)age / STEPS;

    Assert.Equal(sum, curve.Integrate(age), 4);
    if (age > 0.3f) { Assert.NotEqual(age * curve.Evaluate(age), curve.Integrate(age), 2); }
  }

  [Fact]
  public void AColorChangesByTheSameRules() {
    var curve = new ColorCurve((0.2f, Vector3.UnitX), (0.6f, Vector3.UnitY), (0.6f, Vector3.UnitZ));
    Assert.Equal(Vector3.UnitX, curve.Evaluate(0));
    Assert.True(Vector3.Distance(new Vector3(0.5f, 0.5f, 0), curve.Evaluate(0.4f)) < 0.0001f);
    Assert.Equal(Vector3.UnitZ, curve.Evaluate(0.6f));
    Assert.Equal(new Vector3(2), new ColorCurve(new Vector3(2)).Evaluate(0.3f));
  }

  [Fact]
  public void RefusesPointsThatMakeNoSense() {
    Assert.Throws<ArgumentException>(() => new Curve());
    Assert.Throws<ArgumentException>(() => new ColorCurve());
    foreach (var age in new[] { -0.1f, 1.1f, 0.4f, float.NaN }) {
      Assert.Throws<ArgumentException>(() => new Curve((0.5f, 1), (age, 1)));
      Assert.Throws<ArgumentException>(() => new ColorCurve((0.5f, default), (age, default)));
    }

    foreach (var value in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity }) {
      Assert.Throws<ArgumentOutOfRangeException>(() => new Curve(value));
      Assert.Throws<ArgumentOutOfRangeException>(() => new ColorCurve(new Vector3(0, value, 0)));
    }
  }
}
