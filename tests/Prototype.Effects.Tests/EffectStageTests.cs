// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Engine;
using Sylphie.Graphics;

namespace Prototype.Effects.Tests;

public sealed class EffectStageTests {
  private readonly static MeshId _lamp = new(2);
  private readonly EffectStage _stage = new([new MeshId(0), new MeshId(1), _lamp], new ImageId(0));

  [Fact]
  public void TheBallsGetBrighterAlongTheScreen() {
    var frame = Fill(ImageEffect.Bloom);
    var camera = new OrbitCamera();
    var lamps = frame.GetInstances(_lamp).ToArray();
    Assert.Equal(EffectStage.LampCount, lamps.Length);
    for (var index = 1; index < lamps.Length; index++) {
      Assert.True(GetPeak(lamps[index]) > GetPeak(lamps[index - 1]));
      var (here, before) = (Project(lamps[index]), Project(lamps[index - 1]));
      Assert.True(here.X > before.X);
      Assert.Equal(before.Y, here.Y, 4);
    }

    Vector2 Project(MeshInstance instance) {
      return camera.Project(instance.World.Translation, 1.6f);
    }
  }

  /// <summary>Without bloom, nothing would be seen in the scene that shows it.</summary>
  [Fact]
  public void SomeBallsGlowAndOthersDoNot() {
    var peaks = Fill(ImageEffect.Bloom).GetInstances(_lamp).ToArray().Select(GetPeak).ToArray();
    Assert.True(peaks[0] < Bloom.Default.Threshold);
    Assert.True(peaks[^1] > Bloom.Default.Threshold * 3);
  }

  [Theory]
  [InlineData(ImageEffect.Fog, 1)]
  [InlineData(ImageEffect.Fog, 2)]
  [InlineData(ImageEffect.Fog, 3)]
  [InlineData(ImageEffect.DepthOfField, 1)]
  [InlineData(ImageEffect.DepthOfField, 2)]
  [InlineData(ImageEffect.DepthOfField, 3)]
  public void HasTheSameDistancesInEveryView(ImageEffect effect, int turns)
    => Assert.Equal(GetDepths(effect, 0), GetDepths(effect, turns));

  /// <summary>Everything that is blurred in its own way, before the focus, in it, and after it.</summary>
  [Theory]
  [InlineData(-8, -4)]
  [InlineData(-3, 3)]
  [InlineData(4, 8)]
  public void EveryKindOfThingIsOnBothSidesOfTheFocusAndInIt(float closest, float farthest) {
    var frame = Fill(ImageEffect.DepthOfField);
    var camera = CreateCamera(0);
    var images = frame.Billboards.ToArray().Where(billboard => IsThere(billboard.Position)).ToArray();
    Assert.Contains(images, image => image is { Cutoff: > 0, Color.W: 1 });
    Assert.Contains(images, image => image is { Cutoff: > 0, Color.W: < 1 });
    Assert.Contains(images, image => image is { Cutoff: 0, IsAdditive: false });
    Assert.Contains(images, image => image.IsAdditive);
    var boxes = frame.GetInstances(new MeshId(0)).ToArray().Where(box => IsThere(box.World.Translation)).ToArray();
    // The ground is flat.
    Assert.Contains(boxes, box => box.Tint.W >= 1 && box.World.M22 > 1);
    Assert.Contains(boxes, box => box.Tint.W < 1);

    // With the depth in the direction that the camera looks, from the center.
    bool IsThere(Vector3 place) {
      var depth = -Vector3.Dot(place with { Y = 0 }, camera.Direction);
      return depth >= closest && depth <= farthest;
    }
  }

  [Fact]
  public void TheColorsGoFromGrayToEveryHue() {
    var boxes = Fill(ImageEffect.ColorGrading).GetInstances(new MeshId(0)).ToArray();
    Assert.True(boxes.Count(box => MathF.Abs(box.Tint.X - box.Tint.Y) < 0.001f &&
                                   MathF.Abs(box.Tint.Y - box.Tint.Z) < 0.001f) >= 5);
    Assert.Contains(boxes, box => box.Tint.X > box.Tint.Y * 4 && box.Tint.X > box.Tint.Z * 4);
    Assert.Contains(boxes, box => box.Tint.Y > box.Tint.X * 2 && box.Tint.Y > box.Tint.Z * 2);
    Assert.Contains(boxes, box => box.Tint.Z > box.Tint.X * 4 && box.Tint.Z > box.Tint.Y * 2);
  }

  /// <summary>An instance, an image with a mask that vanishes, smoke, and a glow, all of them over the box of the center.</summary>
  [Theory]
  [InlineData(0)]
  [InlineData(1)]
  [InlineData(2)]
  [InlineData(3)]
  public void EveryKindOfTransparencyIsOverTheCenterInEveryView(int turns) {
    var frame = Fill(ImageEffect.Fog);
    var camera = CreateCamera(turns);
    var front = frame.Billboards.ToArray().Where(IsOverTheCenter).ToArray();
    Assert.Contains(front, billboard => billboard is { Cutoff: > 0, Color.W: > 0 and < 1 });
    Assert.Contains(front, billboard => billboard is { Cutoff: 0, IsAdditive: false });
    Assert.Contains(front, billboard => billboard.IsAdditive);
    Assert.Contains(frame.GetInstances(new MeshId(0)).ToArray(),
      instance => instance.Tint.W < 1 && IsBetween(instance.World.Translation));

    bool IsOverTheCenter(Billboard billboard) {
      return IsBetween(billboard.Position);
    }

    // Closer to the camera than the box of the center, and less than a meter to a side.
    bool IsBetween(Vector3 place) {
      return Vector3.Dot(place, camera.Direction) > 1 && MathF.Abs(Vector3.Dot(place, camera.Right)) < 1 &&
             new Vector2(place.X, place.Z).Length() < 4;
    }
  }

  [Theory]
  [InlineData(ImageEffect.Occlusion)]
  [InlineData(ImageEffect.Bloom)]
  [InlineData(ImageEffect.Fog)]
  [InlineData(ImageEffect.DepthOfField)]
  [InlineData(ImageEffect.ColorGrading)]
  public void TheSceneStaysOnTheGround(ImageEffect effect) {
    var frame = Fill(effect);
    Assert.All(frame.Billboards.ToArray(), billboard => Assert.True(billboard.Position.Y >= 0));
    // The ground is the only box below zero.
    Assert.Single(frame.GetInstances(new MeshId(0)).ToArray(), instance => instance.World.Translation.Y < 0);
  }

  [Fact]
  public void NeedsEveryMesh()
    => Assert.Throws<ArgumentException>(() => new EffectStage([new MeshId(0)], new ImageId(0)));

  /// <summary>Distance of everything from the camera, in order and in centimeters.</summary>
  private int[] GetDepths(ImageEffect effect, int turns) {
    var frame = Fill(effect);
    var view = CreateCamera(turns).View;
    return [
      .. frame.Meshes.SelectMany(mesh => frame.GetInstances(mesh).ToArray())
        .Select(instance => instance.World.Translation)
        .Concat(frame.Billboards.ToArray().Select(billboard => billboard.Position))
        .Select(place => (int)MathF.Round(Vector3.Transform(place, view).Z * 100)).Order()
    ];
  }

  private RenderFrame Fill(ImageEffect effect) {
    var frame = new RenderFrame();
    _stage.Fill(frame, effect);
    return frame;
  }

  private static OrbitCamera CreateCamera(int turns) {
    var camera = new OrbitCamera();
    camera.Turn(turns);
    camera.Update(10);
    return camera;
  }

  /// <summary>What the bloom compares: the largest component of the light of a ball, which is only its own.</summary>
  private static float GetPeak(MeshInstance lamp)
    => MathF.Max(lamp.Tint.X, MathF.Max(lamp.Tint.Y, lamp.Tint.Z));
}
