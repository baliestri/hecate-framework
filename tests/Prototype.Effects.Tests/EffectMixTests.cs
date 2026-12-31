// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Effects.Tests;

public sealed class EffectMixTests {
  private readonly static Air _air = new(new Vector3(0.5f, 0.6f, 0.7f), 0.1f, 1, 3);
  private readonly static DepthOfField _focus = new(30, 2, 0.4f);
  private readonly static ColorGrading _grading = new(1, 0.2f, -0.4f, new Vector4(1, 0.5f, 0, 0.6f));

  /// <summary>The renderer prepares what is on in the frame, and a key can turn on what is off.</summary>
  [Fact]
  public void WhatIsOffCanBePrepared() {
    var mix = new EffectMix(ImageEffect.Occlusion, 40, focus: DepthOfField.Disabled);
    var frame = new RenderFrame();
    mix.Fill(frame);
    Assert.Equal((DepthOfField.Disabled, Air.Disabled), (frame.DepthOfField, frame.Air));
    mix.FillToPrepare(frame);
    var prepared = (frame.DepthOfField, frame.Air);
    Assert.False(mix.IsOn(ImageEffect.DepthOfField));
    mix.Toggle(ImageEffect.DepthOfField);
    mix.Toggle(ImageEffect.Air);
    mix.Fill(frame);
    Assert.Equal(prepared, (frame.DepthOfField, frame.Air));
    Assert.NotEqual(0, frame.DepthOfField.Strength);
    Assert.NotEqual(0, frame.Air.Density);
  }

  [Theory]
  [InlineData(ImageEffect.Occlusion, false)]
  [InlineData(ImageEffect.Bloom, false)]
  [InlineData(ImageEffect.Fog, true)]
  [InlineData(ImageEffect.DepthOfField, false)]
  [InlineData(ImageEffect.ColorGrading, false)]
  [InlineData(ImageEffect.Air, false)]
  public void OnlyTheSceneOfTheFogStartsWithIt(ImageEffect shown, bool hasFog) {
    var frame = Fill(new EffectMix(shown, 40));
    Assert.Equal(AmbientOcclusion.Default, frame.AmbientOcclusion);
    Assert.Equal(Bloom.Default, frame.Bloom);
    Assert.Equal(hasFog ? new Fog(EffectMix.FogColor, 0.08f, 40) : Fog.Disabled, frame.Fog);
  }

  /// <summary>They change the whole image, so the other scenes are shown without them.</summary>
  [Fact]
  public void OnlyTheirScenesStartWithBlurWithOtherColorsAndWithAir() {
    foreach (var shown in Enum.GetValues<ImageEffect>()) {
      var frame = Fill(new EffectMix(shown, 40));
      Assert.Equal(shown is ImageEffect.DepthOfField, frame.DepthOfField != DepthOfField.Disabled);
      Assert.Equal(shown is ImageEffect.ColorGrading, frame.ColorGrading != ColorGrading.Disabled);
      Assert.Equal(shown is ImageEffect.Air, frame.Air != Air.Disabled);
    }

    Assert.Equal(40, Fill(new EffectMix(ImageEffect.DepthOfField, 40)).DepthOfField.Distance);
  }

  [Fact]
  public void EachEffectIsTurnedOnAndOffByItself() {
    for (var combination = 0; combination < 64; combination++) {
      var mix = new EffectMix(ImageEffect.Fog, 40, focus: _focus, grading: _grading, air: _air);
      foreach (var effect in Enum.GetValues<ImageEffect>())
        if ((combination & 1 << (int)effect) != 0) { mix.Toggle(effect); }

      var frame = Fill(mix);
      Assert.Equal((combination & 1) != 0, frame.AmbientOcclusion == AmbientOcclusion.Disabled);
      Assert.Equal((combination & 2) != 0, frame.Bloom == Bloom.Disabled);
      Assert.Equal((combination & 4) != 0, frame.Fog == Fog.Disabled);
      Assert.Equal((combination & 8) != 0, frame.DepthOfField == DepthOfField.Disabled);
      Assert.Equal((combination & 16) != 0, frame.ColorGrading == ColorGrading.Disabled);
      Assert.Equal((combination & 32) != 0, frame.Air == Air.Disabled);
    }
  }

  /// <summary>The shape goes with any values of the blur, and stays while it is off or gets stronger.</summary>
  [Fact]
  public void KeepsTheShapeOfTheBlur() {
    var mix = new EffectMix(ImageEffect.DepthOfField, 40, focus: _focus) { Shape = new BlurShape(6, 1) };
    Assert.Equal(_focus with { Shape = new BlurShape(6, 1) }, Fill(mix).DepthOfField);
    mix.Toggle(ImageEffect.DepthOfField);
    Assert.Equal(DepthOfField.Disabled, Fill(mix).DepthOfField);
    mix.Toggle(ImageEffect.DepthOfField);
    mix.Strengthen(ImageEffect.DepthOfField, 1);
    Assert.Equal(new BlurShape(6, 1), Fill(mix).DepthOfField.Shape);
    mix.Shape = BlurShape.Disc;
    Assert.Equal(BlurShape.Disc, Fill(mix).DepthOfField.Shape);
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
      DepthOfField.Disabled, ColorGrading.Disabled, Air.Disabled);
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
    Assert.True(frame.Air.Density > 0);
    Assert.True(frame.Air.Top > frame.Air.Bottom);
  }

  /// <summary>With a perspective, the zoom changes the distance, and the target would leave the focus.</summary>
  [Fact]
  public void TheFocusAndTheFogOfTheSceneFollowTheTarget() {
    var mix = new EffectMix(ImageEffect.DepthOfField, 40);
    mix.Toggle(ImageEffect.Fog);
    var before = Fill(mix);
    mix.Follow(20);
    var after = Fill(mix);
    Assert.Equal(before.DepthOfField with { Distance = 20 }, after.DepthOfField);
    Assert.Equal(before.Fog with { Start = 20 }, after.Fog);
  }

  [Fact]
  public void GivenDistancesDoNotFollowTheTarget() {
    var fog = new Fog(EffectMix.FogColor, 0.1f, 30);
    var mix = new EffectMix(ImageEffect.Fog, 40, fog: fog, focus: _focus);
    mix.Follow(20);
    Assert.Equal((fog, _focus), (Fill(mix).Fog, Fill(mix).DepthOfField));
  }

  /// <summary>Turned off on the command line, they have the values of the scene when a key turns them on.</summary>
  [Fact]
  public void WhatStartsOffFollowsTheTargetToo() {
    var mix = new EffectMix(ImageEffect.Fog, 40, fog: Fog.Disabled, focus: DepthOfField.Disabled);
    mix.Follow(20);
    mix.Toggle(ImageEffect.Fog);
    mix.Toggle(ImageEffect.DepthOfField);
    Assert.Equal((20, 20), (Fill(mix).Fog.Start, Fill(mix).DepthOfField.Distance));
  }

  /// <summary>In every frame of a zoom, and not only when it ends.</summary>
  [Fact]
  public void TheTargetIsSharpDuringTheZoom() {
    var camera = new PerspectiveCamera { Target = new Vector3(2, 1, 5) };
    var mix = new EffectMix(ImageEffect.DepthOfField, camera.Distance);
    camera.Zoom(6);
    for (var step = 0; step < 60; step++) {
      camera.Update(1f / 60);
      mix.Follow(camera.Distance);
      Assert.Equal(camera.GetDepth(camera.Target), Fill(mix).DepthOfField.Distance, 0.001f);
    }
  }

  [Fact]
  public void AGivenFogIsOnInEveryScene()
    => Assert.True(new EffectMix(ImageEffect.Bloom, 40, fog: new Fog(EffectMix.FogColor, 0.1f, 30))
      .IsOn(ImageEffect.Fog));

  [Fact]
  public void GivenValuesAreTheOnesOfTheFrame() {
    var frame = Fill(new EffectMix(ImageEffect.Fog, 40, focus: _focus, grading: _grading, air: _air));
    Assert.Equal(_focus, frame.DepthOfField);
    Assert.Equal(_grading, frame.ColorGrading);
    Assert.Equal(_air, frame.Air);
  }

  /// <summary>The frame refuses a top below the bottom.</summary>
  [Fact]
  public void TheTopOfTheAirStaysBetweenItsLimits() {
    var mix = new EffectMix(ImageEffect.Air, 40, air: _air);
    mix.RaiseAir(0.5f);
    Assert.Equal(_air with { Top = 3.5f }, Fill(mix).Air);
    mix.RaiseAir(-100);
    Assert.Equal(_air with { Top = 1 }, Fill(mix).Air);
    mix.RaiseAir(100);
    Assert.Equal(_air with { Top = 10 }, Fill(mix).Air);
  }

  /// <summary>One that was asked for above what the keys reach stays there until it is moved.</summary>
  [Fact]
  public void AHigherAirStaysWhereItIs() {
    var mix = new EffectMix(ImageEffect.Air, 40, air: _air with { Top = 20 });
    mix.RaiseAir(0);
    Assert.Equal(20, Fill(mix).Air.Top);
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
  [InlineData(ImageEffect.Air)]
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
        ImageEffect.Air => frame.Air.Density,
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
