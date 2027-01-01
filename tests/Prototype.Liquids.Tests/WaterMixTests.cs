// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Prototype.Liquids.Tests;

public sealed class WaterMixTests {
  private readonly WaterMix _mix = new(WaterMix.Create(LiquidLook.Calm), 1);

  /// <summary>These are the ones that the wiki has.</summary>
  [Fact]
  public void HasALookForEachWater() {
    Assert.Equal((0.55f, 0.06f, 0.2f, 0, 0.2f), Describe(LiquidLook.Calm));
    Assert.Equal((0.55f, 0.12f, 0.8f, 0.45f, 0.6f), Describe(LiquidLook.Windy));
    Assert.Equal((0.55f, 0.3f, 1, 1, 1), Describe(LiquidLook.Turbulent));

    static (float, float, float, float, float) Describe(LiquidLook look) {
      var water = WaterMix.Create(look);
      Assert.Equal((1, 0), (water.Shine, water.PixelsPerMeter));
      return (water.Clarity, water.Foam, water.FoamRoughness, water.Crests, water.Ripples);
    }
  }

  [Fact]
  public void ChangesOnlyTheChosenValue() {
    _mix.Change(1);
    Assert.Equal(WaterMix.Create(LiquidLook.Calm) with { Clarity = 0.6f }, _mix.Water);
    _mix.Choose(1);
    _mix.Change(-1);
    Assert.Equal(WaterMix.Create(LiquidLook.Calm) with { Clarity = 0.6f, Foam = 0.04f }, _mix.Water);
  }

  [Fact]
  public void GoesAroundTheValues() {
    _mix.Choose(-2);
    _mix.Change(1);
    Assert.Equal(WaterMix.Create(LiquidLook.Calm) with { PixelsPerMeter = 4 }, _mix.Water);
    _mix.Choose(2);
    _mix.Change(-1);
    Assert.Equal(0.5f, _mix.Water.Clarity);
  }

  /// <summary>The renderer refuses anything else.</summary>
  [Theory]
  [InlineData(1)]
  [InlineData(-1)]
  public void EveryValueStaysInWhatALiquidAccepts(int direction) {
    for (var value = 0; value < WaterMix.Count; value++) {
      for (var press = 0; press < 200; press++) _mix.Change(direction);

      _mix.Choose(1);
    }

    var frame = new RenderFrame();
    frame.AddLiquid(new MeshId(0), Matrix4x4.Identity, _mix.Water);
    Assert.Equal(direction > 0 ? 1 : 0, _mix.Water.Ripples);
  }

  [Fact]
  public void SaysTheValuesAndWhichOneIsChosen() {
    Assert.Equal([
      "> Clarity: 0.55 m", "  Foam: 0.06 m", "  Foam roughness: 0.2", "  Crests: 0", "  Ripples: 0.2", "  Shine: 1",
      "  Pixels per meter: 0", "  River speed: 1 m/s"
    ], _mix.Lines);
    _mix.Choose(2);
    _mix.Change(1);
    Assert.Equal(("  Clarity: 0.55 m", "> Foam roughness: 0.3"), (_mix.Lines[0], _mix.Lines[2]));
  }

  /// <summary>It belongs to the river, so another look does not change it.</summary>
  [Fact]
  public void ChangesTheSpeedOfTheRiver() {
    _mix.Choose(-1);
    _mix.Change(1);
    Assert.Equal((1.25f, WaterMix.Create(LiquidLook.Calm)), (_mix.Speed, _mix.Water));
    _mix.Show(LiquidLook.Turbulent);
    Assert.Equal((1.25f, "> River speed: 1.25 m/s"), (_mix.Speed, _mix.Lines[^1]));
    for (var press = 0; press < 50; press++) _mix.Change(-1);

    Assert.Equal(0, _mix.Speed);
  }

  /// <summary>The frame has no memory of its own.</summary>
  [Fact]
  public void KeepsTheLinesUntilSomethingChanges() {
    var lines = _mix.Lines;
    Assert.Same(lines, _mix.Lines);
    _mix.Change(1);
    Assert.NotSame(lines, _mix.Lines);
  }

  /// <summary>Going to another look keeps what is being changed.</summary>
  [Fact]
  public void GoesThroughTheLooks() {
    _mix.Choose(1);
    _mix.Show(LiquidLook.Turbulent);
    Assert.Equal(WaterMix.Create(LiquidLook.Turbulent), _mix.Water);
    Assert.StartsWith(">", _mix.Lines[1], StringComparison.Ordinal);
  }
}
