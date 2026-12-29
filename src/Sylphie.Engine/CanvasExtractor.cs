// Copyright (c) Bruno Sales <me@baliestri.dev>. Licensed under the zlib/libpng License.
// See the LICENSE file in the repository root for full license text.

using System.Diagnostics.CodeAnalysis;
using Sylphie.Graphics;
using Sylphie.UI;

namespace Sylphie.Engine;

/// <summary>Copies the interface to the frame that will be rendered.</summary>
public static class CanvasExtractor {
  /// <summary>Adds the rectangles of the canvas to the frame, over the ones already there.</summary>
  [SuppressMessage("ReSharper", "ForCanBeConvertedToForeach",
    Justification = "An enumerator of the interface would create garbage in each frame.")]
  public static void Extract(Canvas canvas, RenderFrame frame) {
    ArgumentNullException.ThrowIfNull(canvas);
    ArgumentNullException.ThrowIfNull(frame);
    var quads = canvas.Quads;
    // An index, unlike an enumerator of the interface, creates no garbage in each frame.
    for (var index = 0; index < quads.Count; index++) {
      var quad = quads[index];
      frame.AddOverlay(new OverlayQuad(quad.Area, quad.Source, quad.Color, quad.Clip, quad.Radius, quad.Thickness));
    }
  }
}
