// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class RenderFrameTests {
  [Fact]
  public void AcceptsLightsUpToTheMaximum() {
    var frame = new RenderFrame();
    for (var index = 0; index < RenderFrame.MAXIMUM_LIGHTS; index++) frame.AddLight(Lamp(index));

    Assert.Throws<InvalidOperationException>(() => frame.AddLight(Lamp(0)));
    Assert.Equal(RenderFrame.MAXIMUM_LIGHTS, frame.Lights.Count);
    frame.Clear();
    frame.AddLight(Lamp(7));
    Assert.Equal([Lamp(7)], frame.Lights);
  }

  [Fact]
  public void ForgetsTheMeshesThatItNoLongerDraws() {
    var frame = new RenderFrame();
    for (var mesh = 0; mesh < 1000; mesh++) {
      frame.Clear();
      frame.AddInstance(new MeshId(mesh), default);
      Assert.Equal([new MeshId(mesh)], frame.Meshes);
      Assert.InRange(frame.KnownMeshes, 1, 2);
    }
  }

  [Fact]
  public void KeepsTheMemoryOfTheMeshesThatItDrawsAgain() {
    const int INSTANCES = 1000;
    var frame = new RenderFrame();
    Draw();
    Draw();
    Assert.Equal(0, Garbage.Measure(Draw));

    void Draw() {
      frame.Clear();
      for (var index = 0; index < INSTANCES; index++) frame.AddInstance(new MeshId(index % 2), default);
    }
  }

  /// <summary>Who reads a frame finds only what it shows.</summary>
  [Fact]
  public void WhatOnlyCastsShadowsIsNotAnInstance() {
    var frame = new RenderFrame();
    frame.AddCaster(new MeshId(3), Matrix4x4.Identity);
    frame.AddInstance(new MeshId(5), default);
    Assert.Equal([new MeshId(5)], frame.Meshes);
    Assert.Empty(frame.GetInstances(new MeshId(3)).ToArray());
    Assert.Equal([new MeshId(3)], frame.Casters.Meshes);
    frame.Clear();
    Assert.Empty(frame.Casters.Meshes);
  }

  [Fact]
  public void ListsTheMeshesInTheOrderOfTheirNumbers() {
    var frame = new RenderFrame();
    foreach (var mesh in new[] { 5, 1, 9, 5, 0, 1 }) frame.AddInstance(new MeshId(mesh), default);

    Assert.Equal([0, 1, 5, 9], frame.Meshes.Select(mesh => mesh.Index));
    frame.Clear();
    Assert.Empty(frame.Meshes);
  }

  [Fact]
  public void ForgetsTheLiquidsWhenCleared() {
    var frame = new RenderFrame();
    var water = new Liquid(Vector4.One) { Clarity = 0.5f };
    frame.AddLiquid(new MeshId(4), Matrix4x4.Identity, water);
    Assert.Equal([new LiquidInstance(new MeshId(4), Matrix4x4.Identity, water)], frame.Liquids.ToArray());
    // They are not instances of a mesh, which cast shadows.
    Assert.Empty(frame.Meshes);
    frame.Clear();
    Assert.True(frame.Liquids.IsEmpty);
  }

  [Theory]
  [InlineData(-0.1f)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void RefusesALiquidWithAnInvalidClarity(float clarity)
    => Refuse(new Liquid(Vector4.One) { Clarity = clarity });

  [Theory]
  [InlineData(-0.1f, 1)]
  [InlineData(float.NaN, 1)]
  [InlineData(float.PositiveInfinity, 1)]
  [InlineData(1, 0)]
  [InlineData(1, 0.5f)]
  [InlineData(1, 1.5f)]
  [InlineData(1, float.NaN)]
  public void RefusesALiquidWithAnInvalidColor(float value, float opacity) {
    Refuse(new Liquid(new Vector4(value, 1, 1, opacity)));
    Refuse(new Liquid(new Vector4(1, value, 1, opacity)));
    Refuse(new Liquid(new Vector4(1, 1, value, opacity)));
  }

  [Theory]
  [InlineData(-0.1f)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void RefusesALiquidWithAnInvalidLook(float value) {
    Refuse(new Liquid(Vector4.One) { Foam = value });
    Refuse(new Liquid(Vector4.One) { FoamRoughness = value });
    Refuse(new Liquid(Vector4.One) { Crests = value });
    Refuse(new Liquid(Vector4.One) { Ripples = value });
    Refuse(new Liquid(Vector4.One) { Shine = value });
    Refuse(new Liquid(Vector4.One) { Emission = value });
    Refuse(new Liquid(Vector4.One) { ImageSize = value });
    Refuse(new Liquid(Vector4.One) { PixelsPerMeter = value });
    Refuse(new Liquid(Vector4.One) { Thickness = value });
  }

  [Fact]
  public void RefusesALiquidWithMoreThanAllOfALook() {
    Refuse(new Liquid(Vector4.One) { FoamRoughness = 1.01f });
    Refuse(new Liquid(Vector4.One) { Crests = 1.01f });
    Refuse(new Liquid(Vector4.One) { Ripples = 1.01f });
  }

  /// <summary>An image without a size would repeat without end inside of each pixel.</summary>
  [Fact]
  public void RefusesALiquidWhoseImageHasNoSize()
    => Refuse(new Liquid(Vector4.One) { ImageSize = 0 });

  [Fact]
  public void AcceptsTheEndsOfEachLook() {
    var frame = new RenderFrame();
    frame.AddLiquid(new MeshId(0), Matrix4x4.Identity, new Liquid(Vector4.One));
    frame.AddLiquid(new MeshId(0), Matrix4x4.Identity, new Liquid(Vector4.One) {
      Clarity = 100, Foam = 50, FoamRoughness = 1, Crests = 1, Ripples = 1, Shine = 20, Emission = 20,
      ImageSize = 0.01f,
      PixelsPerMeter = 1000
    });
    Assert.Equal(2, frame.Liquids.Length);
  }

  /// <summary>It can go to either side, and as far as a game runs.</summary>
  [Fact]
  public void RefusesOnlyALiquidThatWentToNoPlace() {
    Refuse(new Liquid(Vector4.One) { Shift = double.NaN });
    Refuse(new Liquid(Vector4.One) { Shift = double.PositiveInfinity });
    Refuse(new Liquid(Vector4.One) { Shift = double.NegativeInfinity });
    var frame = new RenderFrame();
    frame.AddLiquid(new MeshId(0), Matrix4x4.Identity, new Liquid(Vector4.One) { Shift = -1e9 });
    Assert.Equal(1, frame.Liquids.Length);
  }

  /// <summary>A liquid that only has a color is a flat surface that hides everything, and has the size of an image.</summary>
  [Fact]
  public void ALiquidStartsWithOnlyItsColor()
    => Assert.Equal(new Liquid(Vector4.One) {
      Clarity = 0, Foam = 0, FoamRoughness = 0, Crests = 0, Ripples = 0, Shine = 0, Emission = 0, ImageSize = 1,
      PixelsPerMeter = 0
    }, new Liquid(Vector4.One));

  [Theory]
  [InlineData(double.NaN)]
  [InlineData(double.PositiveInfinity)]
  [InlineData(double.NegativeInfinity)]
  public void RefusesATimeThatIsNotFinite(double time) {
    var frame = new RenderFrame { Time = 3 };
    Assert.Throws<ArgumentOutOfRangeException>(() => frame.Time = time);
    Assert.Equal(3, frame.Time);
  }

  /// <summary>The game chooses it, as it does with the camera.</summary>
  [Fact]
  public void KeepsTheTimeWhenCleared() {
    var frame = new RenderFrame { Time = -1e9 };
    frame.Clear();
    Assert.Equal(-1e9, frame.Time);
  }

  /// <summary>Forgetting the color must not draw something black.</summary>
  [Fact]
  public void RefusesALiquidThatIsNotDescribed()
    => Refuse(default);

  [Fact]
  public void AcceptsALiquidBrighterThanWhite() {
    var frame = new RenderFrame();
    frame.AddLiquid(new MeshId(0), Matrix4x4.Identity, new Liquid(new Vector4(3, 0, 1.5f, 1)));
    Assert.Equal(1, frame.Liquids.Length);
  }

  [Fact]
  public void ForgetsTheBillboardsWhenCleared() {
    var frame = new RenderFrame();
    frame.AddBillboard(new Billboard(Vector3.One, Vector2.One, Vector4.One));
    Assert.Equal(Vector3.One, Assert.Single(frame.Billboards.ToArray()).Position);
    frame.Clear();
    Assert.Empty(frame.Billboards.ToArray());
  }

  [Theory]
  [InlineData(0, false, false)]
  [InlineData(0, true, false)]
  [InlineData(0.5f, false, false)]
  [InlineData(1, false, true)]
  public void AcceptsMasks(float cutoff, bool isAdditive, bool castsShadow) {
    var frame = new RenderFrame();
    frame.AddBillboard(Square() with { Cutoff = cutoff, IsAdditive = isAdditive, CastsShadow = castsShadow });
    Assert.Single(frame.Billboards.ToArray());
  }

  [Theory]
  [InlineData(-0.1f, false, false)]
  [InlineData(1.1f, false, false)]
  [InlineData(float.NaN, false, false)]
  [InlineData(0.5f, true, false)]
  [InlineData(0, false, true)]
  public void RefusesAMaskThatMakesNoSense(float cutoff, bool isAdditive, bool castsShadow) {
    var frame = new RenderFrame();
    Assert.Throws<ArgumentException>(() =>
      frame.AddBillboard(Square() with { Cutoff = cutoff, IsAdditive = isAdditive, CastsShadow = castsShadow }));
    Assert.Empty(frame.Billboards.ToArray());
  }

  [Theory]
  [InlineData(0)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void RefusesAnOrientationThatIsNotATurn(float w) {
    var billboard = Square() with { Orientation = new Quaternion(0, 0, 0, w) };
    var frame = new RenderFrame();
    // Only a fixed one reads it.
    frame.AddBillboard(billboard);
    Assert.Throws<ArgumentException>(() => frame.AddBillboard(billboard with { Facing = BillboardFacing.Fixed }));
  }

  private static void Refuse(Liquid liquid) {
    var frame = new RenderFrame();
    Assert.Equal("liquid",
      Assert.Throws<ArgumentException>(() => frame.AddLiquid(new MeshId(0), Matrix4x4.Identity, liquid)).ParamName);
    Assert.True(frame.Liquids.IsEmpty);
  }

  private static Billboard Square()
    => new(Vector3.Zero, Vector2.One, Vector4.One);

  private static PointLight Lamp(float x)
    => new(new Vector3(x, 0, 0), 1, Vector3.One);
}
