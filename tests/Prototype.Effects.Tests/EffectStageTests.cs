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

  /// <summary>Only a small light with the largest blur shows its shape well, and each kind is blurred in its own way.</summary>
  [Theory]
  [InlineData(0)]
  [InlineData(1)]
  [InlineData(2)]
  [InlineData(3)]
  public void SmallLightsHaveTheLargestBlurOnBothSidesOfTheFocus(int turns) {
    const float LARGEST_BLUR = 2;
    var frame = Fill(ImageEffect.DepthOfField);
    var camera = CreateCamera(turns);
    new EffectMix(ImageEffect.DepthOfField, camera.Distance).Fill(frame);
    var focus = frame.DepthOfField;
    var opaque = frame.GetInstances(_lamp).ToArray().Select(lamp => lamp.World.Translation).ToArray();
    var added = frame.Billboards.ToArray().Where(image => image is { IsAdditive: true, Emission: > 10 })
      .Select(image => image.Position).ToArray();
    foreach (var lights in new[] { opaque, added }) {
      var blurs = lights.Select(GetBlur).ToArray();
      Assert.True(blurs.Count(blur => blur <= -LARGEST_BLUR) >= 4);
      Assert.True(blurs.Count(blur => blur >= LARGEST_BLUR) >= 4);
    }

    // Before the focus when it is negative.
    float GetBlur(Vector3 place) {
      var away = Vector3.Dot(place - camera.Target, -camera.Direction);
      return MathF.CopySign(MathF.Max(MathF.Abs(away) - focus.Range, 0) * focus.Strength, away);
    }
  }

  /// <summary>
  ///   Things in the focus with a ground behind them that is out of it, which is where one blur for each pixel would show.
  /// </summary>
  [Theory]
  [InlineData(0)]
  [InlineData(1)]
  [InlineData(2)]
  [InlineData(3)]
  public void WhatIsTransparentAndSharpHasABlurredGroundBehindIt(int turns) {
    var frame = Fill(ImageEffect.DepthOfField);
    new EffectMix(ImageEffect.DepthOfField, 40).Fill(frame);
    var camera = CreateCamera(turns);
    var glass = frame.GetInstances(new MeshId(0)).ToArray().Where(box => box.Tint.W < 1)
      .Select(box => box.World.Translation + new Vector3(0, box.World.M22, 0));
    Assert.Contains(glass, IsSharpOverABlurredGround);
    var images = frame.Billboards.ToArray();
    Assert.Contains(images, image => image is { Cutoff: > 0, Color.W: < 1 } &&
                                     IsSharpOverABlurredGround(image.Position + new Vector3(0, image.Size.Y, 0)));
    Assert.Contains(images, image => image.IsAdditive && IsSharpOverABlurredGround(image.Position));

    // From the top of a thing, the ground is where the camera looks through it.
    bool IsSharpOverABlurredGround(Vector3 top) {
      var depth = -Vector3.Dot(top, camera.Direction);
      var behind = top.Y / camera.Direction.Y;
      return MathF.Abs(depth) < frame.DepthOfField.Range && depth + behind > frame.DepthOfField.Range + 2;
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
  [InlineData(ImageEffect.Air)]
  public void TheSceneStaysOnTheGround(ImageEffect effect) {
    var frame = Fill(effect);
    Assert.All(frame.Billboards.ToArray(), billboard => Assert.True(billboard.Position.Y >= 0));
    // The ground is the only box below zero.
    Assert.Single(frame.GetInstances(new MeshId(0)).ToArray(), instance => instance.World.Translation.Y < 0);
  }

  /// <summary>What the scene of the air is for: things taller than it, things inside of it, and one of each kind.</summary>
  [Fact]
  public void TheAirHasEveryKindOfThingInsideAndTowersThatLeaveIt() {
    var frame = Fill(ImageEffect.Air);
    new EffectMix(ImageEffect.Air, 40).Fill(frame);
    var (bottom, top) = (frame.Air.Bottom, frame.Air.Top);
    var boxes = frame.GetInstances(new MeshId(0)).ToArray().Where(box => box.World.Translation.Y >= 0).ToArray();
    Assert.Contains(boxes, box => box.Tint.W >= 1 && box.World.M22 > top + 1);
    Assert.Contains(boxes, box => box.Tint.W >= 1 && box.World.M22 < top / 2);
    Assert.Contains(boxes, box => box.Tint.W < 1);
    var inside = frame.Billboards.ToArray().Where(image => image.Position.Y >= bottom && image.Position.Y < top)
      .ToArray();
    Assert.Contains(inside, image => image is { Cutoff: > 0, Color.W: 1, CastsShadow: true });
    Assert.Contains(inside, image => image is { Cutoff: > 0, Color.W: < 1 });
    Assert.Contains(inside, image => image is { Cutoff: 0, IsAdditive: false });
    Assert.Contains(inside, image => image.IsAdditive);
  }

  [Fact]
  public void TheLanternsHaveOtherColorsAndOtherSizes() {
    var lights = Fill(ImageEffect.Air).Lights.ToArray();
    Assert.True(lights.Length >= 3);
    Assert.Equal(lights.Length, lights.Select(light => light.Radius).Distinct().Count());
    Assert.Equal(lights.Length, lights.Select(light => light.Color / light.Color.Length()).Distinct().Count());
  }

  [Fact]
  public void TheSunAndTheLanternsAreTurnedOffByThemselves() {
    _stage.HasSun = false;
    var dark = Fill(ImageEffect.Air);
    Assert.Equal(Vector3.Zero, dark.SunColor);
    Assert.NotEmpty(dark.Lights.ToArray());
    (_stage.HasSun, _stage.HasLanterns) = (true, false);
    var day = Fill(ImageEffect.Air);
    Assert.NotEqual(Vector3.Zero, day.SunColor);
    Assert.Empty(day.Lights.ToArray());
    Assert.Equal(dark.GetInstances(_lamp).Length, day.GetInstances(_lamp).Length);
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
