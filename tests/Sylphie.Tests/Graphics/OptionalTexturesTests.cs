// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Assets;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class OptionalTexturesTests {
  private readonly static Air _air = new(Vector3.One, 0.05f, 0, 4);
  private readonly static DepthOfField _focus = new(40, 3, 0.3f);

  [Fact]
  public void ANewFrameNeedsNone()
    => Assert.Equal(default, Find(new RenderFrame()));

  [Fact]
  public void EachOneIsNeededByItsOwnEffect() {
    Assert.Equal(new OptionalTextures(true, false, false, false), Find(new RenderFrame { DepthOfField = _focus }));
    Assert.Equal(new OptionalTextures(false, false, true, false), Find(new RenderFrame { Air = _air }));
    Assert.Equal(new OptionalTextures(false, false, false, true),
      Find(new RenderFrame { Resolution = SceneResolution.FromScale(0.5f) }));
  }

  [Fact]
  public void AFrameCanNeedAllOfThem()
    => Assert.Equal(new OptionalTextures(true, true, true, true),
      Find(new RenderFrame {
        DepthOfField = _focus, Air = _air, Resolution = SceneResolution.FromHeight(180, ImageFilter.Nearest)
      }, true));

  /// <summary>Values that are kept while the effect is off, and a resolution that gives the size of the window.</summary>
  [Fact]
  public void WhatIsOffNeedsNone()
    => Assert.Equal(default,
      Find(new RenderFrame {
        DepthOfField = _focus with { Strength = 0 }, Air = _air with { Density = 0 },
        Resolution = SceneResolution.FromHeight(2000)
      }));

  /// <summary>Something transparent only needs more with depth of field, and depth of field only with it.</summary>
  [Fact]
  public void WhatIsTransparentNeedsItsOwnOnlyWhenItIsBlurred() {
    Assert.Equal(new OptionalTextures(true, true, false, false), Find(new RenderFrame { DepthOfField = _focus }, true));
    Assert.Equal(default, Find(new RenderFrame(), true));
    Assert.Equal(default, Find(new RenderFrame { DepthOfField = _focus with { Strength = 0 } }, true));
  }

  [Fact]
  public void WhatIsNeededIsWhatTheFrameUsesAndWhatWasPrepared() {
    var used = new OptionalTextures(false, false, true, true);
    var prepared = new OptionalTextures(true, false, false, false);
    Assert.Equal(new OptionalTextures(true, false, true, true), used | prepared);
    Assert.Equal(used, used | default(OptionalTextures));
    Assert.Equal(new OptionalTextures(true, true, false, false),
      prepared | new OptionalTextures(false, true, false, false));
  }

  [Fact]
  public void AReleaseForgetsWhatWasPreparedAndNotUsed() {
    var prepared = new OptionalTextures(true, true, true, false);
    Assert.Equal(default, prepared & default(OptionalTextures));
    Assert.Equal(new OptionalTextures(true, false, false, false),
      prepared & new OptionalTextures(true, false, false, true));
    Assert.Equal(prepared, prepared & new OptionalTextures(true, true, true, true));
  }

  private static OptionalTextures Find(RenderFrame frame, bool hasTransparent = false)
    => OptionalTextures.Create(frame, SceneArea.Create(frame.Resolution, 640, 360), hasTransparent);
}
