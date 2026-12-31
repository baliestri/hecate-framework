// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Hd2d.Tests;

public sealed class ImageMixTests {
  private const float DISTANCE = 40;

  private readonly static ImageEffect[] _effects = Enum.GetValues<ImageEffect>();

  public static TheoryData<bool, float> Moments => new() { { false, 0 }, { false, 1 }, { true, 0 }, { true, 1 } };

  /// <summary>Every combination: each effect only depends on itself.</summary>
  [Theory]
  [MemberData(nameof(Moments))]
  public void EachEffectIsOnOrOffByItself(bool isNight, float rain) {
    var (mix, frame) = (new ImageMix(), new RenderFrame());
    for (var chosen = 0; chosen < 1 << _effects.Length; chosen++) {
      foreach (var effect in _effects) mix.Set(effect, IsChosen(chosen, effect));

      mix.Fill(frame, Looks.Get(isNight, rain), DISTANCE);
      foreach (var effect in _effects) {
        Assert.Equal(IsChosen(chosen, effect), mix.IsOn(effect));
        Assert.Equal(IsChosen(chosen, effect), IsSeen(frame, effect));
      }
    }

    static bool IsChosen(int chosen, ImageEffect effect) {
      return (chosen >> (int)effect & 1) == 1;
    }
  }

  /// <summary>What was turned off comes back as it was.</summary>
  [Fact]
  public void AnEffectKeepsItsStrengthWhileItIsOff() {
    var (mix, frame) = (new ImageMix { Bloom = 1.5f }, new RenderFrame());
    mix.Fill(frame, Looks.Get(false, 0), DISTANCE);
    var before = frame.Bloom;
    mix.Set(ImageEffect.Bloom, false);
    mix.Fill(frame, Looks.Get(false, 0), DISTANCE);
    mix.Set(ImageEffect.Bloom, true);
    mix.Fill(frame, Looks.Get(false, 0), DISTANCE);
    Assert.Equal(before, frame.Bloom);
  }

  [Fact]
  public void TheStrengthsMultiplyTheOnesOfTheLook() {
    var (mix, frame, look) = (new ImageMix { Bloom = 2, Fog = 0.5f }, new RenderFrame(), Looks.Get(true, 0));
    mix.Fill(frame, look, DISTANCE);
    Assert.Equal(look.Bloom.Strength * 2, frame.Bloom.Strength, 0.0001f);
    Assert.Equal(look.Bloom.Threshold, frame.Bloom.Threshold);
    Assert.Equal(look.Fog.Density / 2, frame.Fog.Density, 0.0001f);
    (mix.Bloom, mix.Fog) = (0, 0);
    mix.Fill(frame, look, DISTANCE);
    Assert.False(IsSeen(frame, ImageEffect.Bloom) || IsSeen(frame, ImageEffect.Fog));
  }

  /// <summary>
  ///   The zoom of a camera with perspective changes the distance, and what it follows stays sharp and without fog.
  /// </summary>
  [Theory]
  [MemberData(nameof(Moments))]
  public void TheFocusAndTheFogFollowTheDistance(bool isNight, float rain) {
    var (mix, frame, look) = (new ImageMix(), new RenderFrame(), Looks.Get(isNight, rain));
    ICamera camera = new PerspectiveCamera();
    for (var step = 0; step < 6; step++) {
      mix.Fill(frame, look, camera.Distance);
      Assert.Equal(camera.Distance, frame.DepthOfField.Distance, 0.0001f);
      Assert.Equal(camera.Distance + look.Fog.Start, frame.Fog.Start, 0.0001f);
      Assert.True(frame.Fog.Start >= camera.Distance);
      camera.Zoom(1);
      camera.Update(0.1f);
    }
  }

  /// <summary>What is off is prepared too, or turning it on would stop the village for a moment.</summary>
  [Fact]
  public void PreparesWhatIsOff() {
    var (mix, frame) = (new ImageMix { Pixels = PixelSize.Large }, new RenderFrame());
    foreach (var effect in _effects) mix.Set(effect, false);

    mix.FillToPrepare(frame, Looks.Get(false, 0), DISTANCE);
    Assert.True(IsSeen(frame, ImageEffect.Air) && IsSeen(frame, ImageEffect.Focus));
    Assert.Equal((640, 360), frame.Resolution.GetSize(1920, 1080));
  }

  [Theory]
  [InlineData(PixelSize.Window, 1920, 1080)]
  [InlineData(PixelSize.Half, 960, 540)]
  [InlineData(PixelSize.Large, 640, 360)]
  public void HasTheSizeThatWasChosen(PixelSize pixels, int width, int height) {
    var (mix, frame) = (new ImageMix { Pixels = pixels }, new RenderFrame());
    mix.Fill(frame, Looks.Get(false, 0), DISTANCE);
    Assert.Equal((width, height), frame.Resolution.GetSize(1920, 1080));
  }

  /// <summary>The rain changes the values little by little, without going out of what the renderer takes.</summary>
  [Theory]
  [InlineData(false)]
  [InlineData(true)]
  public void TheRainChangesTheLookLittleByLittle(bool isNight) {
    var (mix, frame) = (new ImageMix(), new RenderFrame());
    var densities = new List<float>();
    for (var step = 0; step <= 20; step++) {
      mix.Fill(frame, Looks.Get(isNight, step / 20f), DISTANCE);
      densities.Add(frame.Fog.Density);
    }

    Assert.True(densities[^1] > densities[0]);
    Assert.All(densities.Zip(densities.Skip(1)), pair => Assert.InRange(pair.Second / pair.First, 1.0001f, 1.1f));
  }

  [Fact]
  public void TheDayAndTheNightHaveTheirOwnValues() {
    var (day, night) = (Looks.Get(false, 0), Looks.Get(true, 0));
    Assert.NotEqual(day.Bloom, night.Bloom);
    Assert.NotEqual(day.Air, night.Air);
    Assert.NotEqual(day.Colors, night.Colors);
    Assert.True(Vector3.Dot(night.Fog.Color, Vector3.One) < Vector3.Dot(day.Fog.Color, Vector3.One) / 4);
  }

  private static bool IsSeen(RenderFrame frame, ImageEffect effect)
    => effect switch {
      ImageEffect.Occlusion => frame.AmbientOcclusion is { Radius: > 0, Strength: > 0 },
      ImageEffect.Bloom => frame.Bloom.Strength > 0,
      ImageEffect.Fog => frame.Fog.Density > 0,
      ImageEffect.Air => frame.Air is { Density: > 0 } air && air.Top > air.Bottom,
      ImageEffect.Focus => frame.DepthOfField.Strength > 0,
      ImageEffect.Colors => frame.ColorGrading != ColorGrading.Disabled,
      var _ => throw new ArgumentOutOfRangeException(nameof(effect), effect, "There is no such effect.")
    };
}
