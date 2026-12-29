// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Core;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class ColorGradingTests {
  private readonly static ColorGrading _warm = new(0.5f, 0.1f, -0.2f, new Vector4(1, 0.5f, 0.2f, 0.4f));

  [Fact]
  public void AFrameStartsWithoutItAndKeepsTheOneThatItReceives() {
    var frame = new RenderFrame();
    Assert.Equal(ColorGrading.Disabled, frame.ColorGrading);
    Assert.Equal(default, ColorGrading.Disabled);
    frame.ColorGrading = _warm;
    frame.Clear();
    Assert.Equal(_warm, frame.ColorGrading);
  }

  [Fact]
  public void EachValueTurnsItOn() {
    Assert.False(ColorGrading.Disabled.IsEnabled);
    Assert.True((ColorGrading.Disabled with { Exposure = -0.01f }).IsEnabled);
    Assert.True((ColorGrading.Disabled with { Contrast = 0.01f }).IsEnabled);
    Assert.True((ColorGrading.Disabled with { Saturation = -0.01f }).IsEnabled);
    Assert.True((ColorGrading.Disabled with { Tint = new Vector4(1, 0, 0, 0.01f) }).IsEnabled);
  }

  /// <summary>A color of which there is nothing changes nothing.</summary>
  [Fact]
  public void ATintWithoutAmountLeavesItOff()
    => Assert.False((ColorGrading.Disabled with { Tint = LinearColor.FromRgb(0xFF8000) with { W = 0 } }).IsEnabled);

  [Theory]
  [InlineData(0, 1)]
  [InlineData(1, 2)]
  [InlineData(-2, 0.25f)]
  public void ExposureDoublesTheLight(float exposure, float expected)
    => AssertClose(new Vector3(expected), (ColorGrading.Disabled with { Exposure = exposure }).GetFilter());

  /// <summary>It multiplies, so what is black stays black.</summary>
  [Theory]
  [InlineData(0, 1, 1, 1)]
  [InlineData(0.5f, 1, 0.75f, 0.5f)]
  [InlineData(1, 1, 0.5f, 0)]
  public void TheTintHasAnAmount(float amount, float red, float green, float blue)
    => AssertClose(new Vector3(red, green, blue),
      (ColorGrading.Disabled with { Tint = new Vector4(1, 0.5f, 0, amount) }).GetFilter());

  [Fact]
  public void GivesTheShaderWhatItMultiplies() {
    var uniforms = PostUniforms.Create(new RenderFrame { ColorGrading = _warm }, Matrix4x4.Identity);
    Assert.Equal(new Vector4(_warm.GetFilter(), 0), uniforms.Filter);
    Assert.Equal(new Vector4(1.1f, 0.8f, 0, 0), uniforms.Grading);
  }

  [Theory]
  [InlineData(1.01f)]
  [InlineData(-1.01f)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  [InlineData(float.NegativeInfinity)]
  public void RefusesValuesThatMakeNoSense(float value) {
    var frame = new RenderFrame { ColorGrading = _warm };
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.ColorGrading = _warm with { Exposure = value * 10 });
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.ColorGrading = _warm with { Contrast = value });
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.ColorGrading = _warm with { Saturation = value });
    Assert.Throws<ArgumentOutOfRangeException>(()
      => frame.ColorGrading = _warm with { Tint = new Vector4(value, 1, 1, 1) });
    Assert.Throws<ArgumentOutOfRangeException>(()
      => frame.ColorGrading = _warm with { Tint = new Vector4(1, value, 1, 1) });
    Assert.Throws<ArgumentOutOfRangeException>(()
      => frame.ColorGrading = _warm with { Tint = new Vector4(1, 1, value, 1) });
    Assert.Throws<ArgumentOutOfRangeException>(()
      => frame.ColorGrading = _warm with { Tint = new Vector4(1, 1, 1, value) });
    Assert.Equal(_warm, frame.ColorGrading);
  }

  [Fact]
  public void AcceptsItsLimits() {
    var frame = new RenderFrame {
      ColorGrading = new ColorGrading(10, 1, 1, Vector4.One)
    };
    frame.ColorGrading = new ColorGrading(-10, -1, -1, Vector4.Zero);
    Assert.True(frame.ColorGrading.IsEnabled);
  }

  [Fact]
  public void ChangingItTakesNoMemory() {
    var frame = new RenderFrame();
    var before = GC.GetAllocatedBytesForCurrentThread();
    for (var index = 0; index < 100; index++) {
      frame.ColorGrading = _warm with { Exposure = index / 100f };
      _ = PostUniforms.Create(frame, frame.Projection);
    }

    Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
  }

  private static void AssertClose(Vector3 expected, Vector3 actual)
    => Assert.True(Vector3.Distance(expected, actual) < 0.0001f, $"{expected} and {actual}");
}
