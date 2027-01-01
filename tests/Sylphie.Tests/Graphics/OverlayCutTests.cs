// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Drawing;
using System.Numerics;
using Sylphie.Graphics;

namespace Sylphie.Tests.Graphics;

public sealed class OverlayCutTests {
  private readonly static OverlayQuad _quad = new(new RectangleF(1, 2, 3, 4), default, Vector4.One, default);
  private readonly RenderFrame _frame = new();

  [Fact]
  public void EqualCutsInSequenceAreSentOnce() {
    var (first, second) = (new OverlayCut { Amount = 0.5f }, new OverlayCut { Saturation = 0.5f, Slant = -2 });
    _frame.AddOverlay(_quad);
    _frame.AddOverlay(_quad, first);
    _frame.AddOverlay(_quad);
    _frame.AddOverlay(_quad, first);
    _frame.AddOverlay(_quad, second);
    Assert.Equal([0, 1, 0, 1, 2], _frame.Overlay.ToArray().Select(quad => quad.Cut));
    Assert.Equal([first, second], _frame.OverlayCuts.ToArray());
    Assert.Equal((0, 2), (_frame.Overlay[3].Lean, _frame.Overlay[4].Lean));
  }

  [Fact]
  public void ClearingForgetsThem() {
    _frame.AddOverlay(_quad, new OverlayCut { Amount = 0.5f });
    _frame.Clear();
    Assert.True(_frame.OverlayCuts.IsEmpty);
    _frame.AddOverlay(_quad, new OverlayCut { Amount = 0.5f });
    Assert.Equal(1, _frame.Overlay[0].Cut);
  }

  [Fact]
  public void TooManyOfThemIsAnError() {
    for (var index = 0; index < ushort.MaxValue; index++) _frame.AddOverlay(_quad, new OverlayCut { Slant = index });

    Assert.Throws<InvalidOperationException>(() => _frame.AddOverlay(_quad, new OverlayCut { Slant = -1 }));
  }
}
