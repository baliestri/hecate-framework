// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Graphics;

namespace Prototype.Effects.Tests;

public sealed class EffectMixTests {
  [Theory]
  [InlineData(ImageEffect.Occlusion, false)]
  [InlineData(ImageEffect.Bloom, false)]
  [InlineData(ImageEffect.Fog, true)]
  public void OnlyTheSceneOfTheFogStartsWithIt(ImageEffect shown, bool hasFog) {
    var frame = Fill(new EffectMix(shown, 40));
    Assert.Equal(AmbientOcclusion.Default, frame.AmbientOcclusion);
    Assert.Equal(Bloom.Default, frame.Bloom);
    Assert.Equal(hasFog ? new Fog(EffectMix.FogColor, 0.08f, 40) : Fog.Disabled, frame.Fog);
  }

  [Fact]
  public void EachEffectIsTurnedOnAndOffByItself() {
    for (var combination = 0; combination < 8; combination++) {
      var mix = new EffectMix(ImageEffect.Fog, 40);
      foreach (var effect in Enum.GetValues<ImageEffect>())
        if ((combination & 1 << (int)effect) != 0) { mix.Toggle(effect); }

      var frame = Fill(mix);
      Assert.Equal((combination & 1) != 0, frame.AmbientOcclusion == AmbientOcclusion.Disabled);
      Assert.Equal((combination & 2) != 0, frame.Bloom == Bloom.Disabled);
      Assert.Equal((combination & 4) != 0, frame.Fog == Fog.Disabled);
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
    var mix = new EffectMix(ImageEffect.Fog, 40, AmbientOcclusion.Disabled, Bloom.Disabled, Fog.Disabled);
    foreach (var effect in Enum.GetValues<ImageEffect>()) {
      Assert.False(mix.IsOn(effect));
      mix.Toggle(effect);
    }

    var frame = Fill(mix);
    Assert.Equal(AmbientOcclusion.Default, frame.AmbientOcclusion);
    Assert.Equal(Bloom.Default, frame.Bloom);
    Assert.Equal(0.08f, frame.Fog.Density);
  }

  [Fact]
  public void AGivenFogIsOnInEveryScene()
    => Assert.True(new EffectMix(ImageEffect.Bloom, 40, fog: new Fog(EffectMix.FogColor, 0.1f, 30))
      .IsOn(ImageEffect.Fog));

  /// <summary>The frame refuses values that are negative.</summary>
  [Theory]
  [InlineData(ImageEffect.Occlusion)]
  [InlineData(ImageEffect.Bloom)]
  [InlineData(ImageEffect.Fog)]
  public void TheStrengthStaysBetweenItsLimits(ImageEffect effect) {
    var mix = new EffectMix(ImageEffect.Fog, 40);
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
        var _ => frame.Fog.Density
      };
    }
  }

  private static RenderFrame Fill(EffectMix mix) {
    var frame = new RenderFrame();
    mix.Fill(frame);
    return frame;
  }
}
