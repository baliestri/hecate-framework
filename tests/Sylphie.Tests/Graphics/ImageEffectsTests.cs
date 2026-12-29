// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class ImageEffectsTests {
  public static TheoryData<float> InvalidValues => [-0.01f, float.NaN, float.PositiveInfinity, float.NegativeInfinity];

  /// <summary>The look of a game that sets nothing depends on these numbers.</summary>
  [Fact]
  public void StartsWithTheDefaults() {
    var frame = new RenderFrame();
    Assert.Equal(new AmbientOcclusion(0.6f, 1.3f), frame.AmbientOcclusion);
    Assert.Equal(new Bloom(1.1f, 0.35f), frame.Bloom);
    Assert.True(frame.AmbientOcclusion.IsEnabled);
    Assert.True(frame.Bloom.IsEnabled);
  }

  [Fact]
  public void KeepsTheEffectsWhenCleared() {
    var frame = new RenderFrame { AmbientOcclusion = new AmbientOcclusion(1, 2), Bloom = new Bloom(3, 4) };
    frame.Clear();
    Assert.Equal(new AmbientOcclusion(1, 2), frame.AmbientOcclusion);
    Assert.Equal(new Bloom(3, 4), frame.Bloom);
  }

  [Theory]
  [InlineData(0, 0, false)]
  [InlineData(0, 1.3f, false)]
  [InlineData(0.6f, 0, false)]
  [InlineData(0.001f, 0.001f, true)]
  public void OcclusionNeedsARadiusAndAStrength(float radius, float strength, bool expected)
    => Assert.Equal(expected, new AmbientOcclusion(radius, strength).IsEnabled);

  [Theory]
  [InlineData(0, 0, false)]
  [InlineData(1.1f, 0, false)]
  [InlineData(0, 0.35f, true)]
  [InlineData(1.1f, 0.001f, true)]
  public void BloomNeedsOnlyAStrength(float threshold, float strength, bool expected)
    => Assert.Equal(expected, new Bloom(threshold, strength).IsEnabled);

  [Fact]
  public void DisabledIsTheDefaultValue() {
    Assert.Equal(default, AmbientOcclusion.Disabled);
    Assert.Equal(default, Bloom.Disabled);
    Assert.False(AmbientOcclusion.Disabled.IsEnabled);
    Assert.False(Bloom.Disabled.IsEnabled);
  }

  [Theory]
  [MemberData(nameof(InvalidValues))]
  public void RefusesValuesThatMakeNoSense(float value) {
    var frame = new RenderFrame();
    Assert.Throws<ArgumentOutOfRangeException>(() =>
      frame.AmbientOcclusion = AmbientOcclusion.Default with { Radius = value });
    Assert.Throws<ArgumentOutOfRangeException>(() =>
      frame.AmbientOcclusion = AmbientOcclusion.Default with { Strength = value });
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.Bloom = Bloom.Default with { Threshold = value });
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.Bloom = Bloom.Default with { Strength = value });
    Assert.Equal(AmbientOcclusion.Default, frame.AmbientOcclusion);
    Assert.Equal(Bloom.Default, frame.Bloom);
  }

  [Fact]
  public void GivesTheShadersTheValuesInTheirOrder() {
    var frame = new RenderFrame { AmbientOcclusion = new AmbientOcclusion(1, 2), Bloom = new Bloom(3, 4) };
    Assert.Equal(new Vector4(1, 2, 3, 4), PostUniforms.Create(frame, frame.Projection).Settings);
  }

  [Fact]
  public void RefusesAProjectionThatCannotBeInverted()
    => Assert.Throws<ArgumentException>(() => PostUniforms.Create(new RenderFrame(), default));

  [Fact]
  public void ChangingTheEffectsTakesNoMemory() {
    var frame = new RenderFrame();
    var before = GC.GetAllocatedBytesForCurrentThread();
    for (var index = 0; index < 100; index++) {
      frame.AmbientOcclusion = AmbientOcclusion.Default with { Strength = index };
      frame.Bloom = index % 2 == 0 ? Bloom.Default : Bloom.Disabled;
    }

    Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
  }
}
