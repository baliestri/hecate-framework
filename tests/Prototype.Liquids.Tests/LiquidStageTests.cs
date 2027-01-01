// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Liquids.Tests;

public sealed class LiquidStageTests {
  private readonly OrbitCamera _camera = new();
  private readonly RenderFrame _frame = new();

  [Theory]
  [InlineData(LiquidPreset.Pond)]
  [InlineData(LiquidPreset.Materials)]
  [InlineData(LiquidPreset.Overlap)]
  public void FillsAFrameWithoutMemory(LiquidPreset preset) {
    var stage = Create(preset);
    Fill(); // The lists of the frame grow only once.
    Fill();
    var before = GC.GetAllocatedBytesForCurrentThread();
    Fill();
    Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

    void Fill() {
      _frame.Clear();
      stage.Fill(_frame, _camera, 1);
    }
  }

  [Fact]
  public void ThePondHasWhatIsSolidTransparentAndWithAMask() {
    Create(LiquidPreset.Pond).Fill(_frame, _camera, 0);
    Assert.Contains(_frame.Billboards.ToArray(), image => image.Cutoff > 0);
    Assert.Contains(_frame.Billboards.ToArray(), image => image is { Cutoff: 0, Color.W: < 1 });
    Assert.All(_frame.Billboards.ToArray(), image => Assert.InRange(image.Color.W, 0, 1));
  }

  /// <summary>They are what the liquids are seen behind, in the depth of the occlusion too.</summary>
  [Fact]
  public void OnlyTheWallAndTheCratesVanish() {
    var stage = Create(LiquidPreset.Pond);
    stage.Opacity = 0.5f;
    stage.Fill(_frame, _camera, 0);
    Assert.Equal(3, _frame.GetInstances(new MeshId(2)).ToArray().Count(instance => instance.Tint.W < 1));
  }

  [Theory]
  [InlineData(LiquidEffects.None, false, false)]
  [InlineData(LiquidEffects.Air, true, false)]
  [InlineData(LiquidEffects.Focus, false, true)]
  [InlineData(LiquidEffects.All, true, true)]
  public void TurnsEachEffectOn(LiquidEffects effects, bool hasAir, bool hasFocus) {
    var stage = Create(LiquidPreset.Overlap);
    stage.Effects = effects;
    stage.Fill(_frame, _camera, 0);
    Assert.Equal((hasAir, hasFocus), (_frame.Air != Air.Disabled, _frame.DepthOfField != DepthOfField.Disabled));
  }

  [Fact]
  public void TurnsTheOcclusionOff() {
    var stage = Create(LiquidPreset.Pond);
    stage.Fill(_frame, _camera, 0);
    Assert.Equal(AmbientOcclusion.Default, _frame.AmbientOcclusion);
    stage.HasOcclusion = false;
    stage.Fill(_frame, _camera, 0);
    Assert.Equal(AmbientOcclusion.Disabled, _frame.AmbientOcclusion);
  }

  [Theory]
  [InlineData(LiquidPreset.Pond)]
  [InlineData(LiquidPreset.Materials)]
  [InlineData(LiquidPreset.Overlap)]
  public void HasLampsOnlyAtNight(LiquidPreset preset) {
    var stage = Create(preset);
    stage.Fill(_frame, _camera, 0);
    var day = (_frame.SunColor, _frame.Lights.Count);
    stage.Light = LiquidLight.Night;
    _frame.Clear();
    stage.Fill(_frame, _camera, 0);
    Assert.Equal(0, day.Count);
    Assert.InRange(_frame.Lights.Count, 3, 8);
    Assert.True(_frame.SunColor.Length() < day.SunColor.Length() / 3);
  }

  /// <summary>A float loses the parts of a second after some days.</summary>
  [Fact]
  public void GivesTheWholeTimeToTheFrame() {
    Create(LiquidPreset.Materials).Fill(_frame, _camera, 1_280_000.0625);
    Assert.Equal(1_280_000.0625, _frame.Time);
  }

  private static LiquidStage Create(LiquidPreset preset)
    => new(
      new StageMeshes(new MeshId(0), new MeshId(1), new MeshId(2), new MeshId(3), new MeshId(4), new MeshId(5),
        new MeshId(6)),
      new StageImages(default, default, default), preset);
}
