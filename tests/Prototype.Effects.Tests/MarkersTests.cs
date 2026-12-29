// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Numerics;
using Sylphie.Graphics;

namespace Prototype.Effects.Tests;

public sealed class MarkersTests {
  [Fact]
  public void ShowsWhatIsOn() {
    var mix = new EffectMix(ImageEffect.Fog, 40);
    mix.Toggle(ImageEffect.DepthOfField);
    mix.Toggle(ImageEffect.ColorGrading);
    var before = Fill(mix);
    mix.Toggle(ImageEffect.Bloom);
    var after = Fill(mix);
    Assert.All(before[1..], marker => Assert.Equal(0, marker.Thickness));
    Assert.Equal(before[^1].Area.Right, before[0].Area.Right);
    Assert.Equal([0, 2, 0, 0, 0], after[1..].Select(marker => marker.Thickness));
    // The line is opaque and does not change, so that an image with an effect can be compared with one without it.
    Assert.Equal(before[0], after[0]);
    Assert.Equal(1, after[0].Color.W);
    Assert.Equal(Markers.Line, after[0].Area);
  }

  private static OverlayQuad[] Fill(EffectMix mix) {
    var frame = new RenderFrame();
    Markers.Fill(frame, mix, new Vector2(1600, 900));
    return frame.Overlay.ToArray();
  }
}
