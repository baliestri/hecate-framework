// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Images.Tests;

public sealed class ImageStageTests {
  private readonly static MeshId[] _meshes =
    [.. Enumerable.Range(0, 3 + Enum.GetValues<Model>().Length).Select(index => new MeshId(index))];

  private readonly static Sunlight _sun = new(335, 42);
  private readonly OrbitCamera _camera = new();
  private readonly RenderFrame _frame = new();

  [Fact]
  public void EveryPresetHasImagesInTheFourViews()
    => Assert.All(Enum.GetValues<ImagePreset>(), preset =>
    {
      var stage = Create(preset);
      for (var turn = 0; turn < 4; turn++) {
        stage.Update(1);
        Fill(stage);
        Assert.NotEqual(0, _frame.Billboards.Length);
        Turn();
      }
    });

  /// <summary>The feet are where the scene says, whatever the camera and the frame of the clip are.</summary>
  [Fact]
  public void TurningTheCameraDoesNotMoveTheTraveler() {
    var stage = Create(ImagePreset.Walk);
    for (var step = 0; step < 50; step++) {
      stage.Update(0.21f);
      Fill(stage);
      var traveler = _frame.Billboards[0];
      Assert.Equal((BillboardFacing.Upright, new Vector2(0.5f, 0)), (traveler.Facing, traveler.Pivot));
      Assert.Equal(0, traveler.Position.Y);
      Turn();
      Fill(stage);
      Assert.Equal(traveler.Position, _frame.Billboards[0].Position);
      Assert.Equal(MathF.Abs(traveler.Source.Width), MathF.Abs(_frame.Billboards[0].Source.Width));
    }
  }

  [Fact]
  public void TheTravelerLooksToWhereTheyGoOnTheScreen() {
    var stage = Create(ImagePreset.Walk);
    var before = 0f;
    for (var step = 0; step < 200; step++) {
      stage.Update(0.05f);
      Fill(stage);
      var traveler = _frame.Billboards[0];
      var place = Vector3.Dot(traveler.Position, _camera.Right);
      // Where a side ends, a step has a part of each direction.
      if (step > 0 &&
          MathF.Abs(place - before) > 0.055f) { Assert.Equal(place > before, traveler.Source.Width > 0); }

      before = place;
    }
  }

  [Theory]
  [InlineData(ImageCost.Plain, BillboardFacing.Camera, false, BillboardLighting.Unlit, false)]
  [InlineData(ImageCost.Mask, BillboardFacing.Upright, true, BillboardLighting.Unlit, false)]
  [InlineData(ImageCost.Light, BillboardFacing.Upright, true, BillboardLighting.Full, false)]
  [InlineData(ImageCost.Shadow, BillboardFacing.Upright, true, BillboardLighting.Full, true)]
  public void EachCostAddsToTheOneBefore(ImageCost cost, BillboardFacing facing, bool hasMask,
    BillboardLighting lighting, bool castsShadow) {
    Fill(Create(ImagePreset.Many, cost));
    Assert.Equal(ImageStage.MANY, _frame.Billboards.Length);
    foreach (var plant in _frame.Billboards)
      Assert.Equal((facing, hasMask, lighting, castsShadow),
        (plant.Facing, plant.Cutoff > 0, plant.Lighting, plant.CastsShadow));
  }

  [Fact]
  public void TheOpacityIsForWhatHasAMask() {
    var stage = Create(ImagePreset.Together);
    stage.Opacity = 0.25f;
    stage.Update(1);
    Fill(stage);
    var masks = _frame.Billboards.ToArray().Where(image => image.Cutoff > 0).ToArray();
    Assert.NotEmpty(masks);
    Assert.All(masks, image => Assert.Equal(0.25f, image.Color.W));
  }

  [Fact]
  public void AChestStaysOpenAndTheOtherStartsAgain() {
    var stage = Create(ImagePreset.Clips);
    Fill(stage);
    var closed = _frame.Billboards[0].Source;
    stage.Update(Pictures.Open.Seconds);
    Fill(stage);
    Assert.NotEqual(closed, _frame.Billboards[0].Source);
    Assert.Equal(closed, _frame.Billboards[1].Source);
    stage.Update(ImageStage.CHEST_SECONDS - Pictures.Open.Seconds);
    Fill(stage);
    Assert.Equal(closed, _frame.Billboards[0].Source);
  }

  /// <summary>The floor stays, so that what vanishes is seen over it.</summary>
  [Fact]
  public void TheModelsVanishWithTheirMask() {
    var stage = Create(ImagePreset.Textures);
    stage.Opacity = 0.25f;
    Fill(stage);
    Assert.Equal(1, _frame.GetInstances(_meshes[2])[0].Tint.W);
    Assert.All(_meshes[3..], mesh =>
    {
      var instances = _frame.GetInstances(mesh).ToArray();
      Assert.NotEmpty(instances);
      Assert.All(instances, instance => Assert.Equal(0.25f, instance.Tint.W));
    });
  }

  [Fact]
  public void NeedsAllTheMeshesAndImages() {
    Assert.Throws<ArgumentException>(()
      => new ImageStage(new MeshId[2], new ImageId[Pictures.Files.Count], ImagePreset.Walk));
    Assert.Throws<ArgumentException>(() => new ImageStage(_meshes, [], ImagePreset.Walk));
  }

  private static ImageStage Create(ImagePreset preset, ImageCost cost = ImageCost.Shadow)
    => new(_meshes, new ImageId[Pictures.Files.Count], preset, cost);

  private void Turn() {
    _camera.Turn(1);
    _camera.Update(10);
  }

  private void Fill(ImageStage stage) {
    _frame.Clear();
    stage.Fill(_frame, _camera, _sun);
  }
}
