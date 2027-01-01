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
  [InlineData(LiquidPreset.River)]
  public void FillsAFrameWithoutMemory(LiquidPreset preset) {
    var stage = Create(preset);
    // The lists of the frame grow only once, and the spray has the most after all of it was born again.
    for (var step = 0; step < 50; step++) Fill();

    var before = GC.GetAllocatedBytesForCurrentThread();
    Fill();
    Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

    void Fill() {
      _frame.Clear();
      stage.Update(0.1f);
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
  [InlineData(LiquidPreset.River)]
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

  /// <summary>With another shift, the foam would not go on where two of the parts meet.</summary>
  [Fact]
  public void EveryPartOfTheRiverWentAsFar() {
    var stage = Create(LiquidPreset.River);
    stage.Update(0.5f);
    var (slope, fall, pool) = stage.River;
    Assert.Equal(0.5, slope.Shift, 0.0001);
    Assert.Equal((slope.Shift, slope.Shift), (fall.Shift, pool.Shift));
  }

  /// <summary>
  ///   Past the edge of the rock, what is seen through the water is far below it. Both have the same limit there.
  /// </summary>
  [Fact]
  public void OnlyThePoolIsAsDeepAsItsBottom() {
    var (slope, fall, pool) = Create(LiquidPreset.River).River;
    Assert.Equal((0.47f, 0.47f, 0), (slope.Thickness, fall.Thickness, pool.Thickness));
    Assert.Equal(slope with { Foam = 0 }, fall);
    Assert.Equal(slope with { Thickness = 0 }, pool);
  }

  [Fact]
  public void OnlyTheRiverRuns() {
    var stage = Create(LiquidPreset.Pond);
    stage.Update(1);
    Assert.Equal(0, stage.Flow.Shift);
    Assert.Equal(0, stage.Water.Shift);
  }

  [Fact]
  public void TheWaterSpraysOnlyWhileItFalls() {
    var stage = Create(LiquidPreset.River);
    Run(3);
    var running = CountSpray();
    stage.Flow.Speed = 0.3f;
    Run(3);
    var slow = CountSpray();
    stage.Flow.IsStopped = true;
    Run(3);
    Assert.InRange(running, 30, 200);
    Assert.InRange(slow, 5, running / 2);
    Assert.Equal(0, CountSpray());

    void Run(int seconds) {
      for (var step = 0; step < seconds * 10; step++) stage.Update(0.1f);
    }

    int CountSpray() {
      _frame.Clear();
      stage.Fill(_frame, _camera, 0);
      return _frame.Billboards.ToArray().Count(image => image.Cutoff == 0);
    }
  }

  private static LiquidStage Create(LiquidPreset preset)
    => new(
      new StageMeshes(new MeshId(0), new MeshId(1), new MeshId(2), new MeshId(3), new MeshId(4), new MeshId(5),
        new MeshId(6), new MeshId(7), new MeshId(8), new MeshId(9), new MeshId(10)),
      new StageImages(default, default, default), preset);
}
