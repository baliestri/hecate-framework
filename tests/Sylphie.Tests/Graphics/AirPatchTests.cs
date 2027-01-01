// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class AirPatchTests {
  private readonly static Air _air = new(new Vector3(1, 0.9f, 0.8f), 0.1f, -1, 4);

  private readonly static AirPatch _patch =
    new(new Vector3(3, 2, -5), new Vector3(4, 1.5f, 2), new Vector3(1, 0.5f, 0.25f), 0.2f);

  private readonly RenderFrame _frame = new();

  [Fact]
  public void AFrameForgetsThemWhenCleared() {
    Assert.False(_frame.HasAir);
    _frame.AddAirPatch(_patch);
    Assert.Equal([_patch], _frame.AirPatches.ToArray());
    Assert.True(_frame.HasAir);
    _frame.Clear();
    Assert.Empty(_frame.AirPatches.ToArray());
    Assert.False(_frame.HasAir);
  }

  /// <summary>One that is vanishing gets there without a special case in the game.</summary>
  [Fact]
  public void OneWithoutDensityTurnsNothingOn() {
    _frame.AddAirPatch(_patch with { Density = 0 });
    Assert.False(_frame.HasAir);
    _frame.Air = _air;
    Assert.True(_frame.HasAir);
    Assert.False(_frame.HasAirPatches);
  }

  [Fact]
  public void AcceptsThemUpToTheMaximum() {
    for (var index = 0; index < RenderFrame.MAXIMUM_AIR_PATCHES; index++) _frame.AddAirPatch(_patch);

    Assert.Throws<InvalidOperationException>(() => _frame.AddAirPatch(_patch));
    Assert.Equal(RenderFrame.MAXIMUM_AIR_PATCHES, _frame.AirPatches.Length);
  }

  [Theory]
  [InlineData(-0.01f)]
  [InlineData(float.NaN)]
  [InlineData(float.PositiveInfinity)]
  public void RefusesValuesThatMakeNoSense(float value) {
    AirPatch[] patches = [
      _patch with { Density = value }, _patch with { Color = _patch.Color with { X = value } },
      _patch with { Color = _patch.Color with { Y = value } }, _patch with { Color = _patch.Color with { Z = value } },
      _patch with { Radius = _patch.Radius with { X = value } },
      _patch with { Radius = _patch.Radius with { Y = value } },
      _patch with { Radius = _patch.Radius with { Z = value } }, _patch with { Radius = Vector3.Zero }
    ];
    Assert.All(patches, patch => Assert.Throws<ArgumentException>(() => _frame.AddAirPatch(patch)));
    Assert.Empty(_frame.AirPatches.ToArray());
  }

  [Theory]
  [InlineData(float.NaN)]
  [InlineData(float.NegativeInfinity)]
  public void RefusesAPositionThatIsNowhere(float value) {
    AirPatch[] patches = [
      _patch with { Position = _patch.Position with { X = value } },
      _patch with { Position = _patch.Position with { Y = value } },
      _patch with { Position = _patch.Position with { Z = value } }
    ];
    Assert.All(patches, patch => Assert.Throws<ArgumentException>(() => _frame.AddAirPatch(patch)));
  }

  /// <summary>The parts of the grid are only where there is air, so a patch out of them would be cut.</summary>
  [Theory]
  [InlineData(true, 2, 1.5f, 4, -1)] // Inside of the other air, it changes nothing.
  [InlineData(true, 6, 3, 9, -1)]
  [InlineData(true, -2, 3, 4, -5)]
  [InlineData(false, 2, 1.5f, 3.5f, 0.5f)]
  public void TheGridGoesAroundThemAll(bool hasAir, float height, float radius, float top, float bottom) {
    _frame.Air = hasAir ? _air : Air.Disabled;
    _frame.AddAirPatch(_patch with {
      Position = _patch.Position with { Y = height }, Radius = _patch.Radius with { Y = radius }
    });
    _frame.AddAirPatch(_patch with { Position = new Vector3(0, 500, 0), Density = 0 });
    Assert.Equal(new Vector4(top, bottom, 0, 0), GetLayer());
  }

  [Fact]
  public void TheShaderReceivesOnlyTheOnesThatAreOn() {
    _frame.Air = _air;
    _frame.AddAirPatch(_patch with { Density = 0 });
    _frame.AddAirPatch(_patch);
    var uniforms = AirPatchUniforms.Create(_frame);
    Assert.Equal(new Vector4(4, -1, 0.1f, 1), uniforms.Base);
    Assert.Equal(new Vector4(3, 2, -5, 0.2f), uniforms.Patches[0].Place);
    Assert.Equal(new Vector4(0.25f, 1 / 1.5f, 0.5f, 0), uniforms.Patches[0].Scale);
    Assert.Equal(new Vector4(1, 0.5f, 0.25f, 0), uniforms.Patches[0].Color);
    Assert.Equal(default, uniforms.Patches[1].Place);
  }

  /// <summary>An air without a height would divide by it.</summary>
  [Fact]
  public void TheAirThatIsOffGivesNothingToThePatches() {
    _frame.Air = _air with { Top = -1 };
    _frame.AddAirPatch(_patch);
    Assert.Equal(new Vector4(1, 0, 0, 1), AirPatchUniforms.Create(_frame).Base);
  }

  [Fact]
  public void TakeNoMemory() {
    Assert.Equal(0, Garbage.Measure(Prepare));

    void Prepare() {
      _frame.Clear();
      for (var index = 0; index < RenderFrame.MAXIMUM_AIR_PATCHES; index++) _frame.AddAirPatch(_patch);

      _ = AirPatchUniforms.Create(_frame);
    }
  }

  private Vector4 GetLayer() {
    var grid = AirGrid.Create(_frame.View, _frame.Projection);
    return AirUniforms.Create(_frame, SceneArea.Create(SceneResolution.Window, 160, 100), grid,
      AirRays.Create(_frame.View, _frame.Projection, grid)).Layer;
  }
}
