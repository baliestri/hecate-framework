// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Prototype.Effects.Tests;

public sealed class EffectMixTests {
  private readonly static DepthOfField _focus = new(30, 2, 0.4f);
  private readonly static ColorGrading _grading = new(1, 0.2f, -0.4f, new Vector4(1, 0.5f, 0, 0.6f));

  [Theory]
  [InlineData(ImageEffect.Occlusion, false)]
  [InlineData(ImageEffect.Bloom, false)]
  [InlineData(ImageEffect.Fog, true)]
  [InlineData(ImageEffect.DepthOfField, false)]
  [InlineData(ImageEffect.ColorGrading, false)]
  public void OnlyTheSceneOfTheFogStartsWithIt(ImageEffect shown, bool hasFog) {
    var frame = Fill(new EffectMix(shown, 40));
    Assert.Equal(AmbientOcclusion.Default, frame.AmbientOcclusion);
    Assert.Equal(Bloom.Default, frame.Bloom);
    Assert.Equal(hasFog ? new Fog(EffectMix.FogColor, 0.08f, 40) : Fog.Disabled, frame.Fog);
  }

  /// <summary>They change the whole image, so the other scenes are shown without them.</summary>
  [Fact]
  public void OnlyTheirScenesStartWithBlurAndWithOtherColors() {
    foreach (var shown in Enum.GetValues<ImageEffect>()) {
      var frame = Fill(new EffectMix(shown, 40));
      Assert.Equal(shown is ImageEffect.DepthOfField, frame.DepthOfField != DepthOfField.Disabled);
      Assert.Equal(shown is ImageEffect.ColorGrading, frame.ColorGrading != ColorGrading.Disabled);
    }

    Assert.Equal(40, Fill(new EffectMix(ImageEffect.DepthOfField, 40)).DepthOfField.Distance);
  }

  [Fact]
  public void EachEffectIsTurnedOnAndOffByItself() {
    for (var combination = 0; combination < 32; combination++) {
      var mix = new EffectMix(ImageEffect.Fog, 40, focus: _focus, grading: _grading);
      foreach (var effect in Enum.GetValues<ImageEffect>())
        if ((combination & 1 << (int)effect) != 0) { mix.Toggle(effect); }

      var frame = Fill(mix);
      Assert.Equal((combination & 1) != 0, frame.AmbientOcclusion == AmbientOcclusion.Disabled);
      Assert.Equal((combination & 2) != 0, frame.Bloom == Bloom.Disabled);
      Assert.Equal((combination & 4) != 0, frame.Fog == Fog.Disabled);
      Assert.Equal((combination & 8) != 0, frame.DepthOfField == DepthOfField.Disabled);
      Assert.Equal((combination & 16) != 0, frame.ColorGrading == ColorGrading.Disabled);
    }
  }

  [Fact]
  public void KeepsTheValuesOfWhatIsOff() {
    var mix = new EffectMix(ImageEffect.Bloom, 40, bloom: new Bloom(2, 1));
    mix.Toggle(ImageEffect.Bloom);
    Assert.Equal(Bloom.Disabled, Fill(mix).Bloom);
    mix.Toggle(ImageEffect.Bloom);
    Assert.Equal(new Bloom(2, 1), Fill(mix).Bloom);
  }

  [Fact]
  public void WhatStartsOffHasTheValuesOfTheSceneWhenTurnedOn() {
    var mix = new EffectMix(ImageEffect.Fog, 40, AmbientOcclusion.Disabled, Bloom.Disabled, Fog.Disabled,
      DepthOfField.Disabled, ColorGrading.Disabled);
    foreach (var effect in Enum.GetValues<ImageEffect>()) {
      Assert.False(mix.IsOn(effect));
      mix.Toggle(effect);
    }

    var frame = Fill(mix);
    Assert.Equal(AmbientOcclusion.Default, frame.AmbientOcclusion);
    Assert.Equal(Bloom.Default, frame.Bloom);
    Assert.Equal(0.08f, frame.Fog.Density);
    Assert.True(frame.DepthOfField.Strength > 0);
    Assert.NotEqual(ColorGrading.Disabled, frame.ColorGrading);
  }

  [Fact]
  public void AGivenFogIsOnInEveryScene()
    => Assert.True(new EffectMix(ImageEffect.Bloom, 40, fog: new Fog(EffectMix.FogColor, 0.1f, 30))
      .IsOn(ImageEffect.Fog));

  [Fact]
  public void GivenValuesAreTheOnesOfTheFrame() {
    var frame = Fill(new EffectMix(ImageEffect.Fog, 40, focus: _focus, grading: _grading));
    Assert.Equal(_focus, frame.DepthOfField);
    Assert.Equal(_grading, frame.ColorGrading);
  }

  /// <summary>Zero changes nothing in every value, so all of them go there together.</summary>
  [Fact]
  public void OtherColorsGetWeakerUntilTheyAreTheOnesOfTheScene() {
    var mix = new EffectMix(ImageEffect.ColorGrading, 40, grading: _grading);
    mix.Strengthen(ImageEffect.ColorGrading, -1);
    Assert.Equal(new ColorGrading(0.5f, 0.1f, -0.2f, new Vector4(1, 0.5f, 0, 0.3f)), Fill(mix).ColorGrading);
    mix.Strengthen(ImageEffect.ColorGrading, -100);
    var none = Fill(mix).ColorGrading;
    Assert.Equal((0, 0, 0, 0), (none.Exposure, none.Contrast, none.Saturation, none.Tint.W));
  }

  /// <summary>The frame refuses values out of their limits.</summary>
  [Fact]
  public void OtherColorsStayBetweenTheirLimits() {
    var mix = new EffectMix(ImageEffect.ColorGrading, 40, grading: new ColorGrading(9, -0.9f, 0.9f, Vector4.One));
    mix.Strengthen(ImageEffect.ColorGrading, 100);
    Assert.Equal(new ColorGrading(10, -1, 1, Vector4.One), Fill(mix).ColorGrading);
  }

  /// <summary>The frame refuses values that are negative.</summary>
  [Theory]
  [InlineData(ImageEffect.Occlusion)]
  [InlineData(ImageEffect.Bloom)]
  [InlineData(ImageEffect.Fog)]
  [InlineData(ImageEffect.DepthOfField)]
  [InlineData(ImageEffect.ColorGrading)]
  public void TheStrengthStaysBetweenItsLimits(ImageEffect effect) {
    var mix = new EffectMix(effect, 40);
    var initial = Read();
    mix.Strengthen(effect, 0.1f);
    Assert.True(Read() > initial);
    mix.Strengthen(effect, -100);
    Assert.Equal(0, Read());
    mix.Strengthen(effect, 100);
    var most = Read();
    mix.Strengthen(effect, 1);
    Assert.Equal(most, Read());

    float Read() {
      var frame = Fill(mix);
      return effect switch {
        ImageEffect.Occlusion => frame.AmbientOcclusion.Strength,
        ImageEffect.Bloom => frame.Bloom.Strength,
        ImageEffect.Fog => frame.Fog.Density,
        ImageEffect.DepthOfField => frame.DepthOfField.Strength,
        var _ => frame.ColorGrading.Tint.W
      };
    }
  }

  private static RenderFrame Fill(EffectMix mix) {
    var frame = new RenderFrame();
    mix.Fill(frame);
    return frame;
  }
}
