// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class ColorLookupTests {
  private readonly static ColorTableId _day = new(1);
  private readonly static ColorTableId _dusk = new(2);
  private readonly static ColorLookup _mixed = new(_day, 0.8f) { Next = _dusk, Blend = 0.3f };

  [Fact]
  public void AFrameStartsWithoutItAndKeepsTheOneThatItReceives() {
    var frame = new RenderFrame();
    Assert.Equal(ColorLookup.Disabled, frame.ColorLookup);
    Assert.Equal(default, ColorLookup.Disabled);
    frame.ColorLookup = _mixed;
    frame.Clear();
    Assert.Equal(_mixed, frame.ColorLookup);
  }

  [Fact]
  public void OnlyTheAmountTurnsItOn() {
    Assert.False(ColorLookup.Disabled.IsEnabled);
    Assert.False((_mixed with { Amount = 0 }).IsEnabled);
    Assert.True((_mixed with { Amount = 0.001f }).IsEnabled);
    Assert.True(new ColorLookup(_day).IsEnabled);
  }

  /// <summary>One read of a texture is enough at both ends of a blend.</summary>
  [Fact]
  public void UsesTwoTablesOnlyBetweenThem() {
    Assert.Equal((_day, null), new ColorLookup(_day).GetSeen());
    Assert.Equal((_day, null), (_mixed with { Blend = 0 }).GetSeen());
    Assert.Equal((_day, _dusk), (_mixed with { Blend = 0.001f }).GetSeen());
    Assert.Equal((_day, _dusk), (_mixed with { Blend = 0.999f }).GetSeen());
    Assert.Equal((_dusk, null), (_mixed with { Blend = 1 }).GetSeen());
  }

  [Fact]
  public void ATableMixedWithItselfIsOne()
    => Assert.Equal((_day, null), (_mixed with { Next = _day }).GetSeen());

  [Fact]
  public void GivesTheShaderItsAmounts() {
    Assert.Equal((0.8f, 0.3f), Find(_mixed));
    Assert.Equal((0.8f, 0), Find(_mixed with { Blend = 0 }));
    // The next one is then the only one, in the place of the first.
    Assert.Equal((0.8f, 0), Find(_mixed with { Blend = 1 }));
    Assert.Equal((0, 0), Find(ColorLookup.Disabled));
    // Other values that are kept while it is off do not reach the shaders.
    Assert.Equal((0, 0), Find(_mixed with { Amount = 0 }));

    static (float Amount, float Blend) Find(ColorLookup lookup) {
      var uniforms = PostUniforms.Create(new RenderFrame { ColorLookup = lookup }, Matrix4x4.Identity);
      Assert.Equal(Vector3.One, new Vector3(uniforms.Filter.X, uniforms.Filter.Y, uniforms.Filter.Z));
      Assert.Equal(Vector2.One, new Vector2(uniforms.Grading.X, uniforms.Grading.Y));
      return (uniforms.Filter.W, uniforms.Grading.Z);
    }
  }

  [Theory]
  [InlineData(-0.01f)]
  [InlineData(1.01f)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  [InlineData(float.NegativeInfinity)]
  public void RefusesValuesThatMakeNoSense(float value) {
    var frame = new RenderFrame { ColorLookup = _mixed };
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.ColorLookup = _mixed with { Amount = value });
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.ColorLookup = _mixed with { Blend = value });
    Assert.Equal(_mixed, frame.ColorLookup);
  }

  [Fact]
  public void RefusesToBlendWithNothing() {
    var frame = new RenderFrame();
    Assert.Throws<ArgumentException>(() => frame.ColorLookup = _mixed with { Next = null });
    frame.ColorLookup = _mixed with { Next = null, Blend = 0 };
    Assert.True(frame.ColorLookup.IsEnabled);
  }

  [Fact]
  public void ChangingItTakesNoMemory() {
    var frame = new RenderFrame();
    var registry = new ColorTableRegistry<string>();
    var (first, second) = (registry.Add("first"), registry.Add("second"));
    Assert.Equal(0, Garbage.Measure(index =>
    {
      frame.ColorLookup = new ColorLookup(first) { Next = second, Blend = index % 100 / 100f };
      registry.Verify(frame);
      _ = PostUniforms.Create(frame, frame.Projection);
    }));
  }
}
